using Microsoft.Azure.Functions.Worker.Extensions.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Infra;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Repository.Interfaces;
using PA.NS.Intergration.Service.Interfaces;
using System.Globalization;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PA.NS.Intergration.Service
{
    /// <summary>  
    /// Service to validate and transform JSON data based on field mappings and transformation rules.  
    /// </summary>  
    public class JsonTransformationService : IJsonTransformationService
    {
        private readonly IFieldMappingService _fieldMappingService;
        private readonly IStaticLookupRepository _staticLookupRepository;
        private readonly ITransformationRuleRepository _transformationRuleRepository;
        private readonly IEntityPersistenceService _entityPersistenceService;
        private readonly ILogger<JsonTransformationService> _logger;
        private readonly bool _isDbInsertionEnabled;
        private readonly IDynamicLookupRepository _dynamicLookupRepository;

        public JsonTransformationService(
            IFieldMappingService fieldMappingService,
            IStaticLookupRepository staticLookupRepository,
            ITransformationRuleRepository transformationRuleRepository,
            IEntityPersistenceService entityPersistenceService,
            IConfiguration configuration,
            ILogger<JsonTransformationService> logger,
            IDynamicLookupRepository dynamicLookupRepository)
        {
            _fieldMappingService = fieldMappingService;
            _staticLookupRepository = staticLookupRepository;
            _transformationRuleRepository = transformationRuleRepository;
            _entityPersistenceService = entityPersistenceService;
            _logger = logger;
            _isDbInsertionEnabled = configuration.GetValue<bool>("EnableDbInsertion");
            _dynamicLookupRepository = dynamicLookupRepository;
        }


         public async Task<List<JsonObject>?> ValidateAndTransformJsonArrayAsync(EntityDetails entityDetails, int entityTypeId)
         {
            try
            {
                var mappingsWithRules = await _fieldMappingService.GetFieldMappingsWithRulesAsync(entityTypeId, entityDetails.IsJson);
                var jsonDocument = entityDetails.JsonData;

                // Create a new root object for the destination JSON  
                var destinationJson = new List<JsonObject>();
                var needUpdate = entityDetails.NeedUpdate;


                // Distinct the DestinationPath
                var distinctDestinationPaths = mappingsWithRules
                    .Select(m => m.FieldMapping.DestinationPath)
                    .Distinct();

                var orderPaths = GetJsonPathsArray(jsonDocument.RootElement, entityDetails.EntityInfo.NetSuiteNode);

                var processTasks = orderPaths.Select(async orderPath =>
                {
                    var destinationJson = new JsonObject();
                    // Accumulate changes for the new record  
                    var recordData = new Dictionary<string, string>();
                    // Extract indices from the orderPath
                    var orderPathSegments = orderPath.Split('/');
                    var indices = ExtractIndices(orderPathSegments);


                    foreach (var destinationPath in distinctDestinationPaths)
                    {
                        var soruceitem = mappingsWithRules.Where(x => x.FieldMapping.DestinationPath == destinationPath).FirstOrDefault();
                        if (soruceitem.FieldMapping == null) continue;
                        var sorucepath = soruceitem.FieldMapping.SourcePath;
                        // Replace the indices in the destinationPath dynamically
                        if (string.IsNullOrEmpty(sorucepath)) {

                            if (soruceitem.FieldMapping.IsRequired && !string.IsNullOrEmpty(soruceitem.FieldMapping.DefaultValue))
                            {
                                MapToDestination(destinationJson, soruceitem.FieldMapping, soruceitem.FieldMapping.DefaultValue,0);
                                // Accumulate changes for database update  
                                if (!string.IsNullOrEmpty(soruceitem.FieldMapping.DBColumnName))
                                {
                                    recordData[soruceitem.FieldMapping.DBColumnName] = soruceitem.FieldMapping.DefaultValue;
                                }
                                continue;
                            }
                            else { continue; }
                        }

                        var combinedSourcePath = ReplaceIndices(sorucepath, indices);

                        // Get all the path values
                        var sourcePaths = GetJsonPathsArray(jsonDocument.RootElement, combinedSourcePath);
                        int index = 0;
                        foreach (var sourcePath in sourcePaths)
                        {
                            var sourceElement = GetJsonElementByPath(jsonDocument.RootElement, sourcePath);
                            if (sourceElement.HasValue)
                            {
                                var mappingWithRules = mappingsWithRules.FirstOrDefault(m => m.FieldMapping.DestinationPath == destinationPath);
                                if (mappingWithRules.FieldMapping != null && mappingWithRules.TransformationRules != null)
                                {
                                    var fieldMapping = mappingWithRules.FieldMapping;
                                    var transformationRules = mappingWithRules.TransformationRules;

                                    // Check the condition attribute
                                    if (!string.IsNullOrEmpty(fieldMapping.ConditionAttribute))
                                    {
                                        var conditions = fieldMapping.ConditionAttribute.Trim('{', '}')
                                            .Split(',')
                                            .Select(condition => condition.Split(':'))
                                            .Select(parts => new
                                            {
                                                Path = parts[0].Trim().Trim('"'),
                                                Value = parts[1].Trim().Trim('"')
                                            })
                                            .ToList();

                                        bool allConditionsMet = true;

                                        foreach (var condition in conditions)
                                        {

                                            var sourcePathSegments = sourcePath.Split('/');
                                            var conditionPathSegments = condition.Path.Split('/');

                                            // Replace the last item of sourcePathSegments with the last item of conditionPathSegments
                                            sourcePathSegments[^1] = conditionPathSegments[^1];

                                            // Join the segments back together to form the new path
                                            var newPath = string.Join('/', sourcePathSegments);

                                            // Get the value from the new path
                                            string compareValue = GetJsonElementByPath(jsonDocument.RootElement, newPath)?.GetString() ?? fieldMapping.DefaultValue;

                                            if (compareValue != condition.Value)
                                            {
                                                allConditionsMet = false;
                                                break; // Exit the loop if any condition is not met
                                            }
                                        }

                                        if (!allConditionsMet)
                                        {
                                            continue; // Skip this field if any condition is not met
                                        }
                                    }
                                    string transformedValue = sourceElement?.GetString() ?? fieldMapping.DefaultValue;

                                    foreach (var transformationRule in transformationRules)
                                    {
                                        if (sourceElement != null || fieldMapping.DefaultValue != null) transformedValue = await ApplyTransformationAsync(sourceElement,sourcePath, jsonDocument.RootElement, transformationRule) ?? transformedValue;
                                    }

                                    if (string.IsNullOrEmpty(transformedValue))
                                    {
                                        index++;
                                        continue;
                                    }
                                    var mappingresult = MapToDestination(destinationJson, fieldMapping, transformedValue, index);
                                    index++;
                                    // Accumulate changes for database update  
                                    //if (!string.IsNullOrEmpty(fieldMapping.DBColumnName)&& mappingresult)
                                    //{
                                    //    recordData[fieldMapping.DBColumnName] = transformedValue;
                                    //}
                                }
                            }
                        }
                    }
                    // Perform a single database insert for the new record and get the generated ID  
                    //if (_isDbInsertionEnabled && recordData.Count > 0 && _entityPersistenceService != null && recordData.ContainsKey("externalid"))
                    //{
                    //    int recordId = await _entityPersistenceService.InsertOrUpdateRecordAsync(entityTypeId, recordData);
                    //    if (!recordData.ContainsKey("externalid"))
                    //    {
                    //        destinationJson["externalid"] = recordId;
                    //        destinationJson["identifyKey"] = recordId;
                    //    }
                    //    else
                    //    {
                    //        destinationJson["identifyKey"] = recordId;
                    //    }
                    //}
                    //else
                    //{
                    //    destinationJson["identifyKey"] = entityDetails.MasterKey;
                    //}
                    if (destinationJson.TryGetPropertyValue("custbody11", out JsonNode valueNode))
                    {
                        string valueWithQuotes = valueNode.ToString();
                        string actualValue = valueWithQuotes.Trim('"'); // Remove the surrounding quotes

                        destinationJson["externalid"] = actualValue;
                    }
 
                    destinationJson["identifyKey"] = entityDetails.MasterKey;
                    //destinationJson["externalid"] = entityDetails.MasterKey;
                    return destinationJson;
                });

                // Await all tasks and merge results into destinationJson  
                var parentJsonObjects = await Task.WhenAll(processTasks);

                foreach (var parentJson in parentJsonObjects)
                {
                    var jsonobj = new JsonObject();
                    if (parentJson != null)
                    {
                        SetJsonElementValue(jsonobj, string.Empty, parentJson);
                        destinationJson.Add(jsonobj);
                    }
                }

                _logger.LogInformation("JSON transformation completed successfully for EntityTypeID: {EntityTypeId}", entityTypeId);
                return destinationJson;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred during JSON validation and transformation.");
                throw;
            }
        }
        private Dictionary<string, int> ExtractIndices(string[] segments)
        {
            var indices = new Dictionary<string, int>();
            for (int i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                if (segment.Contains("[") && segment.Contains("]"))
                {
                    var name = segment.Substring(0, segment.IndexOf('['));
                    var index = int.Parse(segment.Substring(segment.IndexOf('[') + 1, segment.IndexOf(']') - segment.IndexOf('[') - 1));
                    indices[name] = index;
                }
            }
            return indices;
        }

        private string ReplaceIndices(string path, Dictionary<string, int> indices)
        {
            foreach (var kvp in indices)
            {
                path = path.Replace($"{kvp.Key}[*]", $"{kvp.Key}[{kvp.Value}]");
            }
            return path;
        }
        private IEnumerable<string> GetJsonPathsArray(JsonElement rootElement, string sourcePath)
        {
            if (string.IsNullOrEmpty(sourcePath))
            {
                // If sourcePath is null or empty, return the root path
                return new List<string> { "$" };
            }
            var segments = sourcePath.Split('/');
            return GetJsonPathsRecursive(rootElement, segments, 0, "");
        }
 
        private IEnumerable<string> GetJsonPathsRecursive(JsonElement currentElement, string[] segments, int index, string currentPath)
        {
            if (index >= segments.Length)
            {
                yield return currentPath;
                yield break;
            }

            var segment = segments[index];
            var isArraySegment = segment.Contains("[");
            var propertyName = isArraySegment ? segment.Substring(0, segment.IndexOf('[')) : segment;
            var arrayIndex = isArraySegment ? segment.Substring(segment.IndexOf('[') + 1, segment.IndexOf(']') - segment.IndexOf('[') - 1) : null;

            // If the currentElement is a string, parse it into a JsonElement
            if (index == 0 && currentElement.ValueKind == JsonValueKind.String)
            {
                var jsonString = currentElement.GetString();
                if (jsonString != null)
                {
                    var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(jsonString));
                    if (JsonDocument.TryParseValue(ref reader, out var jsonDocument))
                    {
                        currentElement = jsonDocument.RootElement;
                    }
                    else
                    {
                        _logger.LogWarning("Failed to parse the string into a JsonElement.");
                        yield break;
                    }
                }
            }

            if (currentElement.ValueKind == JsonValueKind.Array)
            {
                if (arrayIndex == "*")
                {
                    int arrayIndexInt = 0;
                    foreach (var arrayElement in currentElement.EnumerateArray())
                    {
                        var newPath = $"{currentPath}[{arrayIndexInt}]";
                        foreach (var result in GetJsonPathsRecursive(arrayElement, segments, index, newPath))
                        {
                            yield return result;
                        }
                        arrayIndexInt++;
                    }
                }
                else if (int.TryParse(arrayIndex, out int specificIndex))
                {
                    if (specificIndex < currentElement.GetArrayLength())
                    {
                        var arrayElement = currentElement[specificIndex];
                        var newPath = $"{currentPath}[{specificIndex}]";
                        foreach (var result in GetJsonPathsRecursive(arrayElement, segments, index, newPath))
                        {
                            yield return result;
                        }
                    }
                    else
                    {
                        _logger.LogWarning($"Array index '{specificIndex}' is out of bounds.");
                    }
                }
            }
            else if (currentElement.ValueKind == JsonValueKind.Object && currentElement.TryGetProperty(propertyName, out var nextElement))
            {
                if (isArraySegment)
                {
                    if (nextElement.ValueKind == JsonValueKind.Array)
                    {
                        if (arrayIndex == "*")
                        {
                            int arrayIndexInt = 0;
                            foreach (var arrayElement in nextElement.EnumerateArray())
                            {
                                var newPath = $"{currentPath}/{propertyName}[{arrayIndexInt}]";
                                foreach (var result in GetJsonPathsRecursive(arrayElement, segments, index + 1, newPath))
                                {
                                    yield return result;
                                }
                                arrayIndexInt++;
                            }
                        }
                        else if (int.TryParse(arrayIndex, out int specificIndex))
                        {
                            if (specificIndex < nextElement.GetArrayLength())
                            {
                                var arrayElement = nextElement[specificIndex];
                                var newPath = $"{currentPath}/{propertyName}[{specificIndex}]";
                                foreach (var result in GetJsonPathsRecursive(arrayElement, segments, index + 1, newPath))
                                {
                                    yield return result;
                                }
                            }
                            else
                            {
                                _logger.LogWarning($"Array index '{specificIndex}' is out of bounds.");
                            }
                        }
                    }
                    else
                    {
                        _logger.LogWarning($"The property '{propertyName}' is not an array.");
                    }
                }
                else
                {
                    var newPath = $"{currentPath}/{propertyName}";
                    foreach (var result in GetJsonPathsRecursive(nextElement, segments, index + 1, newPath))
                    {
                        yield return result;
                    }
                }
            }
            else
            {
                _logger.LogWarning($"Property '{propertyName}' not found in the current JSON element.");
            }
        }

        private IEnumerable<JsonElement> GetJsonElements(JsonElement rootElement, string sourcePath)
        {
            var segments = sourcePath.Split('/');

            return GetJsonElementsRecursive(rootElement, segments, 0);
        }

        private IEnumerable<JsonElement> GetJsonElementsRecursive(JsonElement currentElement, string[] segments, int index)
        {
            if (index >= segments.Length)
            {
                yield return currentElement;
                yield break;
            }

            var segment = segments[index];
            var isArraySegment = segment.EndsWith("[*]");
            var propertyName = isArraySegment ? segment.Substring(0, segment.Length - 3) : segment;
            // If the currentElement is a string, parse it into a JsonElement
            if (index==0&& currentElement.ValueKind == JsonValueKind.String)
            {
                var jsonString = currentElement.GetString();
                if (jsonString != null)
                {
                    var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(jsonString));
                    if (JsonDocument.TryParseValue(ref reader, out var jsonDocument))
                    {
                        currentElement = jsonDocument.RootElement;
                    }
                    else
                    {
                        _logger.LogWarning("Failed to parse the string into a JsonElement.");
                        yield break;
                    }
                }
            }

            if ( currentElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var arrayElement in currentElement.EnumerateArray())
                {
                    foreach (var result in GetJsonElementsRecursive(arrayElement, segments, index))
                    {
                        yield return result;
                    }
                }
            }
            else if (currentElement.TryGetProperty(propertyName, out var nextElement))
            {
                if (isArraySegment)
                {
                    if (nextElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var arrayElement in nextElement.EnumerateArray())
                        {
                            foreach (var result in GetJsonElementsRecursive(arrayElement, segments, index + 1))
                            {
                                yield return result;
                            }
                        }
                    }
                    else
                    {
                        _logger.LogWarning($"The property '{propertyName}' is not an array.");
                    }
                }
                else
                {
                    foreach (var result in GetJsonElementsRecursive(nextElement, segments, index + 1))
                    {
                        yield return result;
                    }
                }
            }
            else
            {
                _logger.LogWarning($"Property '{propertyName}' not found in the current JSON element.");
            }
        }
        /// <summary>  
        /// Applies transformation rules to a source JSON element.  
        /// </summary>  
        /// <param name="sourceElement">The source JSON element to transform.</param>  
        /// <param name="transformationRule">The transformation rule to apply.</param>  
        /// <returns>The transformed value as a string.</returns>  
        private async Task<string> ApplyTransformationAsync(JsonElement? sourceElement, string sourcepath ,JsonElement? rootElement, TransformationRule transformationRule)
        {
            if (transformationRule == null || sourceElement == null) return null;

            var configuration = JsonSerializer.Deserialize<Dictionary<string, string>>(transformationRule.Configuration);
            string transformedValue = string.Empty;
            transformedValue = sourceElement.Value.GetString();
            switch (transformationRule.RuleName)
            {
                case "StaticLookup":

                    var lookupIdentifier = configuration["LookupIdentifier"];
                    transformedValue = await _staticLookupRepository.GetTargetValueAsync(lookupIdentifier, transformedValue);
                    break;

                case "DateConversion":
                    var sourceFormat = configuration["SourceFormat"];
                    var destinationFormat = configuration["DestinationFormat"];
                    transformedValue = DateFormat(transformedValue, sourceFormat, destinationFormat);
                    break;

                case "DynamicLookup":
                    if (configuration != null && configuration.TryGetValue("LookupIdentifier", out var lookupIdentifierValue))
                    {
                        var dynamicLookup = await _dynamicLookupRepository.GetDynamicLookupByIdentifier(lookupIdentifierValue);
                        if (dynamicLookup != null)
                        {
                            var sourceValue = transformedValue; // Assuming transformedValue is defined in your context
                            transformedValue = await _dynamicLookupRepository.GetTargetColumnValueAsync(
                                dynamicLookup.EntityTable,
                                dynamicLookup.SourceColumn,
                                dynamicLookup.TargetColumn,
                                sourceValue
                            );

                            // Use targetValue as needed
                        }
                    }
                    break;
                case "StringManipulation":
                    if (configuration == null && rootElement ==null) break;
                    foreach (var configItem in configuration)
                    {
                        switch (configItem.Key)
                        {
                            case "Concat":
                                transformedValue = ConcatString(sourceElement.Value,sourcepath, rootElement.Value, configItem.Value, transformedValue);
                                break;
                        
                        }
                    }
                    break;
                case "FormulaEvaluator":
                    if (configuration == null && rootElement == null) break;
                    foreach (var configItem in configuration)
                    {
                        switch (configItem.Key)
                        {
                            case "Formula":
                                transformedValue = FormulaEvaluator(sourceElement.Value, sourcepath, rootElement.Value, configItem.Value, transformedValue);
                                break;

                        }
                    }
                    break;
            }
            return transformedValue;
        }
        private string ConcatString(JsonElement sourceElement,string sourcePath, JsonElement? rootElement, string configValue, string sourceValue)
        {
            var sourcePathSegments = sourcePath.Split('/');
            

            // Replace the last item of sourcePathSegments with the last item of conditionPathSegments
            sourcePathSegments[^1] = configValue;

            // Join the segments back together to form the new path
            var newPath = string.Join('/', sourcePathSegments);

            // Get the value from the new path
            string compareValue = GetJsonElementByPath(rootElement.Value, newPath)?.GetString() ;

           
            return sourceValue+ compareValue;
        }
        private string FormulaEvaluator(JsonElement sourceElement, string sourcePath, JsonElement? rootElement, string configValue, string sourceValue)
        {

            FormulaEvaluator evaluator = new FormulaEvaluator();

            // Step 1: Extract variables from the formula
            HashSet<string> variables = evaluator.ExtractVariables(configValue);

            var variableValues = new Dictionary<string, decimal>();
 

            foreach (var item in variables)
            {
                var sourcePathSegments = sourcePath.Split('/');


                // Replace the last item of sourcePathSegments with the last item of conditionPathSegments
                sourcePathSegments[^1] = item;

                // Join the segments back together to form the new path
                var newPath = string.Join('/', sourcePathSegments);

                // Get the value from the new path
                string compareValue = GetJsonElementByPath(rootElement.Value, newPath)?.GetString();

                if (decimal.TryParse(compareValue, out decimal decimalValue))
                {
                    variableValues.Add(item, decimalValue);
                }
                else
                {
                    return string.Empty;
                }
            }
            var result = evaluator.EvaluateFormula(configValue, variableValues);
            return result == null?string.Empty: result.ToString();
 
        }
        /// <summary>  
        /// Converts a date string from one format to another.  
        /// </summary>  
        /// <param name="sourceValue">The original date string.</param>  
        /// <param name="sourceFormat">The format of the original date string.</param>  
        /// <param name="destinationFormat">The desired format for the date string.</param>  
        /// <returns>The reformatted date string, or the original string if conversion fails.</returns>  
        private string DateFormat(string sourceValue, string sourceFormat, string destinationFormat)
        {
            if (DateTime.TryParseExact(sourceValue, sourceFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return date.ToString(destinationFormat);
            }

            return sourceValue;
        }

        /// <summary>  
        /// Maps a transformed value to the destination JSON structure based on field mapping.  
        /// </summary>  
        /// <param name="destinationJson">The destination JSON object to populate.</param>  
        /// <param name="fieldMapping">The field mapping information.</param>  
        /// <param name="transformedValue">The transformed value to map.</param>  
        private bool MapToDestination(JsonObject destinationJson, FieldMapping fieldMapping, string transformedValue, int? index = null)
        {

            var result = true;
            try
            {
                // Convert the transformed value to the specified destination data type  
                object convertedValue = transformedValue;

                switch (fieldMapping.DestinationDataType.ToLowerInvariant())
                {
                    case "string":  
                    case "date":
                    case "datetime":
                    convertedValue = transformedValue; // No conversion needed  
                        break;
                    case "int":
                    case "integer":
                        if (int.TryParse(transformedValue, out var intValue))
                        {
                            convertedValue = intValue;
                        }
                        else
                        {
                            _logger.LogWarning("Failed to convert {Value} to int for field {Field}.", transformedValue, fieldMapping.DestinationPath);
                            return false;
                        }
                        break;
                    case "bool":
                    case "boolean":
                        if (bool.TryParse(transformedValue, out var boolValue))
                        {
                            convertedValue = boolValue;
                        }
                        else
                        {
                            _logger.LogWarning("Failed to convert {Value} to bool for field {Field}.", transformedValue, fieldMapping.DestinationPath);
                            return false;
                        }
                        break;
                    case "decimal":
                        if (decimal.TryParse(transformedValue, out var decimalValue))
                        {
                            convertedValue = decimalValue;
                        }
                        else
                        {
                            _logger.LogWarning("Failed to convert {Value} to decimal for field {Field}.", transformedValue, fieldMapping.DestinationPath);
                            return false;
                        }
                        break;
                    case "double":
                        if (double.TryParse(transformedValue, out var doubleValue))
                        {
                            convertedValue = doubleValue;
                        }
                        else
                        {
                            _logger.LogWarning("Failed to convert {Value} to double for field {Field}.", transformedValue, fieldMapping.DestinationPath);
                            return false;
                        }
                        break;
                    case "float":
                        if (float.TryParse(transformedValue, out var floatValue))
                        {
                            convertedValue = floatValue;
                        }
                        else
                        {
                            _logger.LogWarning("Failed to convert {Value} to double for field {Field}.", transformedValue, fieldMapping.DestinationPath);
                            return false;
                        }
                        break;
                    // Add other types as needed  
                    default:
                        _logger.LogWarning("Unsupported destination data type {DataType} for field {Field}.", fieldMapping.DestinationDataType, fieldMapping.DestinationPath);
                        return false;
                        break;
                }

                SetJsonElementValue(destinationJson, fieldMapping.DestinationPath, convertedValue, index);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while mapping to the destination path: {DestinationPath}", fieldMapping.DestinationPath);
                throw;
            }
        }

        /// <summary>  
        /// Sets a value at the specified path in the destination JSON.  
        /// </summary>  
        /// <param name="destinationJson">The JSON object to update.</param>  
        /// <param name="path">The JSON path where the value should be set.</param>  
        /// <param name="value">The value to set at the specified path.</param>  
        private void SetJsonElementValue(JsonObject destinationJson, string path, object value, int? arrayIndex = null)
        {
            try
            {
                var pathParts = path.Split(new[] { '/', '.' }, StringSplitOptions.RemoveEmptyEntries);
                JsonObject currentObject = destinationJson;

                if (pathParts.Length > 0)
                {
                    for (int i = 0; i < pathParts.Length; i++)
                    {
                        if (string.IsNullOrEmpty(pathParts[i]))
                        {
                            continue;
                        }
                        // If the path part contains "[*]", it indicates an array  
                        if (pathParts[i].EndsWith("[*]"))
                        {
                            // Extract the array property name by removing "[*]"  
                            var arrayPropertyName = pathParts[i].Substring(0, pathParts[i].Length - 3);

                            // Ensure the array property exists and is a JsonArray  
                            if (!currentObject.ContainsKey(arrayPropertyName) || currentObject[arrayPropertyName] is not JsonArray)
                            {
                                currentObject[arrayPropertyName] = new JsonArray();
                            }

                            var jsonArray = (JsonArray)currentObject[arrayPropertyName];

                            // Ensure the array has enough elements  
                            while (jsonArray.Count <= arrayIndex.Value)
                            {
                                jsonArray.Add(new JsonObject());
                            }

                            // Move the current object pointer to the specified index of the array  
                            currentObject = (JsonObject)jsonArray[arrayIndex.Value];
                        }
                        else
                        {
                            // If it's the last element of the path, set the value  
                            if (i == pathParts.Length - 1)
                            {
                                currentObject[pathParts[i]] = JsonValue.Create(value);
                            }
                            else
                            {
                                // If the property does not exist, create a new JsonObject  
                                if (!currentObject.ContainsKey(pathParts[i]) || currentObject[pathParts[i]] is not JsonObject)
                                {
                                    currentObject[pathParts[i]] = new JsonObject();
                                }

                                // Move the current object pointer to the specified property  
                                currentObject = (JsonObject)currentObject[pathParts[i]];
                            }
                        }
                        //if (i == pathParts.Length - 1)
                        //{
                        //    currentObject[pathParts[i]] = JsonValue.Create(value);
                        //}
                        //else
                        //{
                        //    if (currentObject[pathParts[i]] == null)
                        //    {
                        //        currentObject[pathParts[i]] = new JsonObject();
                        //    }
                        //    currentObject = (JsonObject)currentObject[pathParts[i]];
                        //}
                    }
                }
                else
                {
                    JsonObject appendedObject = (JsonObject)value;
                    foreach (var property in appendedObject)
                    {
                        //var deepCopy = JsonNode.Parse(property.Value.ToJsonString());
                        currentObject[property.Key] = property.Value==null?null: JsonNode.Parse(property.Value.ToJsonString());
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while setting JSON element value at path: {Path}", path);
                throw;
            }
        }

        /// <summary>  
        /// Retrieves a nested property value from a JsonElement based on a JSONPath-like source path.  
        /// </summary>  
        /// <param name="jsonElement">The JSON element to navigate.</param>  
        /// <param name="sourcePath">The JSONPath-like source path, using '/' as separators.</param>  
        /// <returns>The JsonElement if found; otherwise, null.</returns>  
        private JsonElement? GetJsonProperty(JsonElement jsonElement, string sourcePath)
        {
            try
            {
                //var pathParts = sourcePath.Split('/');
                var pathParts = sourcePath.Split(new[] { '/', '.' }, StringSplitOptions.RemoveEmptyEntries);
                JsonElement currentElement = jsonElement;

                foreach (var part in pathParts)
                {
                    if (currentElement.ValueKind == JsonValueKind.Object && currentElement.TryGetProperty(part, out var nextElement))
                    {
                        currentElement = nextElement;
                    }
                    else
                    {
                        return null;
                    }
                }

                return currentElement;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while navigating JSON path: {SourcePath}", sourcePath);
                return null;
            }
        }
        private JsonElement? GetJsonElementByPath(JsonElement rootElement, string sourcePath)
        {
            try
            {
                // If rootElement is a string, parse it into a JsonElement
                if (rootElement.ValueKind == JsonValueKind.String)
                {
                    var jsonString = rootElement.GetString();
                    if (jsonString != null)
                    {
                        var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(jsonString));
                        if (JsonDocument.TryParseValue(ref reader, out var jsonDocument))
                        {
                            rootElement = jsonDocument.RootElement;
                        }
                        else
                        {
                            _logger.LogWarning("Failed to parse the string into a JsonElement.");
                            return null;
                        }
                    }
                }
                var pathParts = sourcePath.Split(new[] { '/', '.' }, StringSplitOptions.RemoveEmptyEntries);
                JsonElement currentElement = rootElement;

                foreach (var part in pathParts)
                {
                    if (part.Contains("[") && part.Contains("]"))
                    {
                        var propertyName = part.Substring(0, part.IndexOf("["));
                        var indexString = part.Substring(part.IndexOf("[") + 1, part.IndexOf("]") - part.IndexOf("[") - 1);

                        if (int.TryParse(indexString, out int index))
                        {
                            if (currentElement.ValueKind == JsonValueKind.Object && currentElement.TryGetProperty(propertyName, out var arrayElement) && arrayElement.ValueKind == JsonValueKind.Array)
                            {
                                currentElement = arrayElement[index];
                            }
                            else
                            {
                                return null;
                            }
                        }
                        else
                        {
                            return null;
                        }
                    }
                    else
                    {
                        if (currentElement.ValueKind == JsonValueKind.Object && currentElement.TryGetProperty(part, out var nextElement))
                        {
                            currentElement = nextElement;
                        }
                        else
                        {
                            return null;
                        }
                    }
                }

                return currentElement;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while navigating JSON path: {SourcePath}", sourcePath);
                return null;
            }
        }
        /// <summary>  
        /// Processes a list mapping by iterating over each item in the source array and applying transformations.  
        /// </summary>  
        /// <param name="rootElement">The root JSON element containing the data.</param>  
        /// <param name="destinationJson">The destination JSON object to populate.</param>  
        /// <param name="fieldMapping">The field mapping information.</param>  
        /// <param name="transformationRules">The transformation rules to apply.</param>  
        //private async Task ProcessListMappingAsync(JsonElement rootElement, JsonObject destinationJson, FieldMapping fieldMapping, IEnumerable<TransformationRule> transformationRules)
        //{
        //    try
        //    {
        //        var sourceList = GetJsonArray(rootElement, fieldMapping.SourcePath);
        //        var destinationArray = new JsonArray();

        //        foreach (var item in sourceList)
        //        {
        //            var itemJson = new JsonObject();
        //            string transformedValue = item?.GetString() ?? fieldMapping.DefaultValue;
        //            foreach (var transformationRule in transformationRules)
        //            {
        //                var transformedValue = await ApplyTransformationAsync(item, transformationRule);
        //                MapToDestination(itemJson, fieldMapping, transformedValue);
        //            }

        //            destinationArray.Add(itemJson);
        //        }

        //        SetJsonElementValue(destinationJson, fieldMapping.DestinationPath, destinationArray);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "An error occurred while processing list mapping for path: {SourcePath}", fieldMapping.SourcePath);
        //        throw;
        //    }
        //}

        /// <summary>  
        /// Retrieves a JSON array based on a JSONPath-like source path.  
        /// </summary>  
        /// <param name="rootElement">The root JSON element containing the data.</param>  
        /// <param name="sourcePath">The JSONPath-like source path.</param>  
        /// <returns>A list of JSON elements corresponding to the array items.</returns>  
        private IEnumerable<JsonElement> GetJsonArray(JsonElement rootElement, string sourcePath)
        {
            try
            {
                var pathParts = sourcePath.Split(new[] { '.', '/' }, StringSplitOptions.RemoveEmptyEntries);
                JsonElement currentElement = rootElement;

                foreach (var part in pathParts)
                {
                    if (part.Contains("[*]"))
                    {
                        var arrayPart = part.Split("[*]")[0];
                        currentElement.TryGetProperty(arrayPart, out var arrayElement);
                        if (arrayElement.ValueKind == JsonValueKind.Array)
                        {
                            return arrayElement.EnumerateArray();
                        }
                        else if (arrayElement.ValueKind == JsonValueKind.Object)
                        {
                            // Single Element Array
                            IEnumerable<JsonElement> retElement = new[] { arrayElement };
                            return retElement;
                        }
                        else
                        {
                            _logger.LogWarning("Array not found or is not an array at path: {PathPart}", arrayPart);
                            return Enumerable.Empty<JsonElement>();
                        }
                    }
                    else
                    {
                        if (currentElement.TryGetProperty(part, out var nextElement))
                        {
                            currentElement = nextElement;
                        }
                        else
                        {
                            _logger.LogWarning("Property not found at path: {PathPart}", part);
                            return Enumerable.Empty<JsonElement>();
                        }
                    }
                }

                return Enumerable.Empty<JsonElement>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving JSON array for path: {SourcePath}", sourcePath);
                return Enumerable.Empty<JsonElement>();
            }
        }

        /// <summary>  
        /// Retrieves the path to the array part of the source path.  
        /// </summary>  
        /// <param name="sourcePath">The JSONPath-like source path.</param>  
        /// <returns>The path to the array part of the source path.</returns>  
        private string GetArrayPath(string sourcePath)
        {
            var pathParts = sourcePath.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join('.', pathParts.TakeWhile(part => part.Contains("[*]")));
        }

        private string GetPropertyValue(JsonElement? sourceElement, string propertyName, FieldMapping fieldMapping)
        {
            if (!string.IsNullOrEmpty(propertyName))
            {
                // Attempt to get the string value from sourceElement  
                return sourceElement?.GetString() ?? fieldMapping.DefaultValue;
            }
            else
            {
                // If propertyName is null or empty, check for DefaultValue in fieldMapping  
                return fieldMapping.DefaultValue;
            }
        }

        /// <summary>  
        /// Extracts the property name from the SourcePath, handling array indicators.  
        /// </summary>  
        /// <param name="sourcePath">The source path potentially containing an array indicator.</param>  
        /// <returns>The property name extracted from the SourcePath.</returns>  
        private string GetPropertyNameFromSourcePath(string sourcePath)
        {
            if (string.IsNullOrEmpty(sourcePath))
            {
                return string.Empty;
            }

            int index = sourcePath.IndexOf("[*].");
            return (index != -1 && index + 4 < sourcePath.Length) ? sourcePath.Substring(index + 4) : string.Empty;
        }
        private bool CheckConditions(FieldMapping fieldMapping, JsonDocument jsonDocument, string sourcePath)
        {
            // Check the condition attribute
            if (!string.IsNullOrEmpty(fieldMapping.ConditionAttribute))
            {
                var conditions = fieldMapping.ConditionAttribute.Trim('{', '}')
                    .Split(',')
                    .Select(condition => condition.Split(':'))
                    .Select(parts => new
                    {
                        Path = parts[0].Trim().Trim('"'),
                        Value = parts[1].Trim().Trim('"')
                    })
                    .ToList();

                bool allConditionsMet = true;

                foreach (var condition in conditions)
                {
                    var sourcePathSegments = sourcePath.Split('/');
                    var conditionPathSegments = condition.Path.Split('/');

                    // Replace the last item of sourcePathSegments with the last item of conditionPathSegments
                    sourcePathSegments[^1] = conditionPathSegments[^1];

                    // Join the segments back together to form the new path
                    var newPath = string.Join('/', sourcePathSegments);

                    // Get the value from the new path
                    string compareValue = GetJsonElementByPath(jsonDocument.RootElement, newPath)?.GetString() ?? fieldMapping.DefaultValue;

                    if (compareValue != condition.Value)
                    {
                        allConditionsMet = false;
                        break; // Exit the loop if any condition is not met
                    }
                }

                return allConditionsMet; // Return the result of condition checks
            }
            return true; // If no conditions, return true
        }
    }
}
