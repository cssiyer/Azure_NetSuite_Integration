using Microsoft.Extensions.Logging;
using Moq;
using PA.NS.Intergration.Infra;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Repository.Interfaces;
using PA.NS.Intergration.Service;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Tests.Services
{
    public class ProcessMessageServiceTests
    {

        private Mock<IProcessMessageRepository> _repositoryMock;
        private Mock<INetsuiteJSONRepository> _netsuiteJSONRepositoryMock;
        private Mock<ILogger<ProcessMessageService>> _loggerMock;
        private Mock<IHttpHelper> _httpHelperMock;
        private ProcessMessageService _service;

        [SetUp]
        public void Setup()
        {
            //var httpHelperInstance = new HttpHelper();

            _repositoryMock = new Mock<IProcessMessageRepository>();
            _netsuiteJSONRepositoryMock = new Mock<INetsuiteJSONRepository>();
            _loggerMock = new Mock<ILogger<ProcessMessageService>>();
            _httpHelperMock = new Mock<IHttpHelper>();

            _service = new ProcessMessageService(
                _repositoryMock.Object,
                _loggerMock.Object,
                _httpHelperMock.Object,
                _netsuiteJSONRepositoryMock.Object);
        }

        private void VerifyLog(LogLevel expectedLogLevel, string expectedMessagePart, bool isItCalled = true)
        {
            _loggerMock.Verify(
                logger => logger.Log(
                    It.Is<LogLevel>(logLevel => logLevel == expectedLogLevel),
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains(expectedMessagePart)), // Simplified to use ToString
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception, string>>()),
                isItCalled ? Times.Once() : Times.Never());
        }

        [Test]
        public async Task ProcessMessageAsync_ShouldReturnNull_WhenEntityTypeNotFound()
        {
            // Arrange
            var messageBody = "{ \"entityTypeId\": 1, \"externalid\": \"ext123\", \"identifyKey\": \"id123\" }";
            _repositoryMock.Setup(repo => repo.GetEntityTypeAsync(1)).ReturnsAsync((EntityType)null);

            // Act
            var result = await _service.ProcessMessageAsync(messageBody, "guid123");

            // Assert
            Assert.IsNull(result);
            VerifyLog(LogLevel.Error, "EntityType with ID 1 not found.");
        }

    }
}
