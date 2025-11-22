using Moq;

namespace PZ_8_TEST
{
    public class OrderProcessorTests
    {
        private readonly Mock<IDatabase> _mockDatabase;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly OrderProcessor _processor;

        public OrderProcessorTests()
        {
            // Arrange (Общая настройка для всех тестов)
            _mockDatabase = new Mock<IDatabase>();
            _mockEmailService = new Mock<IEmailService>();

            // По умолчанию считаем, что база подключена (чтобы не шуметь в обычных тестах)
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);

            _processor = new OrderProcessor(_mockDatabase.Object, _mockEmailService.Object);
        }

        [Fact]
        public void ProcessOrder_ShouldThrowArgumentNullException_WhenOrderIsNull()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => _processor.ProcessOrder(null));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        public void ProcessOrder_ShouldReturnFalse_WhenTotalAmountIsZeroOrNegative(decimal amount)
        {
            // Arrange
            var order = new Order { TotalAmount = amount };

            // Act
            var result = _processor.ProcessOrder(order);

            // Assert
            Assert.False(result);
            // Убеждаемся, что мы даже не пытались сохранить заказ
            _mockDatabase.Verify(db => db.Save(It.IsAny<Order>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_ShouldConnectToDatabase_WhenDatabaseIsNotConnected()
        {
            // Arrange
            var order = new Order { TotalAmount = 10 };
            _mockDatabase.Setup(db => db.IsConnected).Returns(false); // База отключена

            // Act
            _processor.ProcessOrder(order);

            // Assert
            // Проверяем, что метод Connect был вызван ровно 1 раз
            _mockDatabase.Verify(db => db.Connect(), Times.Once);
        }

        [Fact]
        public void ProcessOrder_ShouldSaveOrderAndReturnTrue_WhenAmountIsPositive()
        {
            // Arrange
            var order = new Order { Id = 1, TotalAmount = 50 };

            // Act
            var result = _processor.ProcessOrder(order);

            // Assert
            Assert.True(result);
            Assert.True(order.IsProcessed, "Флаг IsProcessed должен быть установлен в true");
            _mockDatabase.Verify(db => db.Save(order), Times.Once);
        }

        [Fact]
        public void ProcessOrder_ShouldNotSendEmail_WhenAmountIs100OrLess()
        {
            // Arrange
            // Граничный случай: ровно 100
            var order = new Order { Id = 1, TotalAmount = 100, CustomerEmail = "test@test.com" };

            // Act
            _processor.ProcessOrder(order);

            // Assert
            _mockEmailService.Verify(
                email => email.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()),
                Times.Never);
        }

        [Fact]
        public void ProcessOrder_ShouldSendEmail_WhenAmountIsGreaterThan100()
        {
            // Arrange
            var order = new Order { Id = 1, TotalAmount = 100.01m, CustomerEmail = "client@test.com" };

            // Act
            _processor.ProcessOrder(order);

            // Assert
            _mockEmailService.Verify(
                email => email.SendOrderConfirmation("client@test.com", 1),
                Times.Once);
        }

        [Fact]
        public void ProcessOrder_ShouldReturnFalse_WhenDatabaseThrowsException()
        {
            // Arrange
            var order = new Order { TotalAmount = 50 };
            // Имитируем ошибку при сохранении
            _mockDatabase.Setup(db => db.Save(It.IsAny<Order>())).Throws(new Exception("DB Error"));

            // Act
            var result = _processor.ProcessOrder(order);

            // Assert
            Assert.False(result);
            // Важно: проверяем, что при ошибке флаг не проставился (или остался таким, каким был)
            // В текущей реализации кода он ставится ПОСЛЕ сохранения, значит должен быть false
            Assert.False(order.IsProcessed);
        }
    }
}