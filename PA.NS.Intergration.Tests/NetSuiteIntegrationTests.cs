using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;
using Moq;
using PA.NS.Intergration.Infra.Interfaces;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Service.Interfaces;
using System.Text.Json.Nodes;

namespace PA.NS.Intergration.Tests
{
    public class NetSuiteIntegrationTests
    {
        private Mock<ILogger<NetSuiteIntergration>> _loggerMock;
        private Mock<IProcessMessageService> _processMessageServiceMock;
        private Mock<ServiceBusClient> _serviceBusClientMock;
        private NetSuiteIntergration _netSuiteIntegration;

        [SetUp]
        public void Setup()
        {
            _loggerMock = new Mock<ILogger<NetSuiteIntergration>>();
            _processMessageServiceMock = new Mock<IProcessMessageService>();
            _serviceBusClientMock = new Mock<ServiceBusClient>();

            _netSuiteIntegration = new NetSuiteIntergration(
                _loggerMock.Object,
                _serviceBusClientMock.Object,
                _processMessageServiceMock.Object);
        }

        [Test]
        public async Task RunAsync_ShouldProcessMessageAndCallCheckAndResend_WhenResponseIsNotNull()
        {
            // Arrange
            var messageBody = "{ \"identify\": \"someId\" }";
            var message = ServiceBusModelFactory.ServiceBusReceivedMessage(
                body: BinaryData.FromString(messageBody));

            var response = new ProcessResult { Status = 0, RetryCount = 1 };
            _processMessageServiceMock
                .Setup(service => service.ProcessMessageAsync(It.IsAny<string>(), It.IsAny<string>(),false))
                .ReturnsAsync(response);

            // Act
            await _netSuiteIntegration.RunAsync(message);

            // Assert
            _processMessageServiceMock.Verify(service => service.ProcessMessageAsync(It.Is<string>(s => s == messageBody), It.IsAny<string>(),default), Times.Once);
            VerifyLog(LogLevel.Information, "Request Information");
        }

        [Test]
        public async Task RunAsync_ShouldLogError_WhenExceptionIsThrown()
        {
            // Arrange
            var messageBody = "{ \"identify\": \"1\" }";
            var message = ServiceBusModelFactory.ServiceBusReceivedMessage(
                body: BinaryData.FromString(messageBody));

            _processMessageServiceMock
                .Setup(service => service.ProcessMessageAsync(It.IsAny<string>(), It.IsAny<string>(),default))
                .ThrowsAsync(new Exception("Processing Error"));

            // Act
            await _netSuiteIntegration.RunAsync(message);

            // Assert
            VerifyLog(LogLevel.Error, "Exception occurred"); 

        }

        //[Test]
        //public async Task CheckAndResendMessageAsync_ShouldRetryMessage_WhenStatusIsZeroAndRetryCountIsLessThanMax()
        //{
        //    // Arrange
        //    var messageBody = "{ \"identify\": \"someId\" }";
        //    var response = new ProcessResult { Status = 0, RetryCount = 1 };

        //    Environment.SetEnvironmentVariable("RETRY_COUNT", "3");
        //    Environment.SetEnvironmentVariable("RETRY_WAIT_TIME", "0");

        //    var serviceBusSenderMock = new Mock<ServiceBusSender>();
        //    _serviceBusClientMock
        //        .Setup(client => client.CreateSender(It.IsAny<string>()))
        //        .Returns(serviceBusSenderMock.Object);

        //    _processMessageServiceMock
        //        .Setup(service => service.GetStatusForRecord(It.IsAny<ProcessResult>()))
        //        .ReturnsAsync(0);

        //    // Act
        //    await _netSuiteIntegration.CheckAndResendMessageAsync(response, messageBody);

        //    // Assert
        //    serviceBusSenderMock.Verify(sender => sender.SendMessageAsync(It.IsAny<ServiceBusMessage>(),default), Times.Once);
        //    VerifyLog(LogLevel.Information, "Message resent");

        //}

        [Test]
        public async Task CheckAndResendMessageAsync_ShouldNotRetryMessage_WhenRetryCountExceedsMax()
        {
            // Arrange
            var response = new ProcessResult { Status = 0, RetryCount = 4 };

            Environment.SetEnvironmentVariable("RETRY_COUNT", "3");
            Environment.SetEnvironmentVariable("RETRY_WAIT_TIME", "0");

            // Act
            await _netSuiteIntegration.CheckAndResendMessageAsync(response, "");

            // Assert
            _serviceBusClientMock.Verify(client => client.CreateSender(It.IsAny<string>()), Times.Never);
            VerifyLog(LogLevel.Error, "Message resent",false);

        }

        [Test]
        public async Task CheckAndResendMessageAsync_ShouldLogError_WhenRETRY_COUNTIsInvalid()
        {
            // Arrange
            var response = new ProcessResult { Status = 0, RetryCount = 1 };

            Environment.SetEnvironmentVariable("RETRY_COUNT", "invalid_number");
            Environment.SetEnvironmentVariable("RETRY_WAIT_TIME", "0");

            // Act
            await _netSuiteIntegration.CheckAndResendMessageAsync(response, "");

            // Assert
            //_loggerMock.Verify(logger => logger.LogError(It.Is<string>(s => s.Contains("Invalid RETRY_COUNT"))), Times.Once);
            VerifyLog(LogLevel.Error, "Invalid RETRY_COUNT");

        }

        private void VerifyLog(LogLevel expectedLogLevel, string expectedMessagePart, bool isItCalled =true)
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


    }
}