using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Infra
{
    public class FormulaEvaluator
    {
        public decimal? EvaluateFormula(string formula, Dictionary<string, decimal> variableValues)
        {
            // Replace variables with their respective values
            foreach (var variable in variableValues)
            {
                formula = formula.Replace($"{{{variable.Key}}}", variable.Value.ToString());
            }


            // Evaluate the processed formula using DataTable.Compute
            var table = new DataTable();
            table.Rows.Add(table.NewRow());

            try
            {
                table.Columns.Add("Calculation", typeof(decimal), formula);
                return (decimal)table.Rows[0]["Calculation"];
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in formula evaluation: {ex.Message}");
                return null; // Return 0 or handle as needed
            }
        }

        public HashSet<string> ExtractVariables(string formula)
        {
            // Regex to find all variable names enclosed in curly braces
            var matches = Regex.Matches(formula, @"\{([^}]+)\}");
            var variables = new HashSet<string>();

            foreach (Match match in matches)
            {
                variables.Add(match.Groups[1].Value);
            }

            return variables;
        }
    }

}
