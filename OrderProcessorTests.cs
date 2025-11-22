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
           
            _mockDatabase = new Mock<IDatabase>();
            _mockEmailService = new Mock<IEmailService>();

            _mockDatabase.Setup(db => db.IsConnected).Returns(true);

            _processor = new OrderProcessor(_mockDatabase.Object, _mockEmailService.Object);
        }

        [Fact]
        public void ProcessOrder_ShouldThrowArgumentNullException_WhenOrderIsNull()
        {
            Assert.Throws<ArgumentNullException>(() => _processor.ProcessOrder(null));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-10)]
        public void ProcessOrder_ShouldReturnFalse_WhenTotalAmountIsZeroOrNegative(decimal amount)
        {
          
            var order = new Order { TotalAmount = amount };

          
            var result = _processor.ProcessOrder(order);

            
            Assert.False(result);
            
            _mockDatabase.Verify(db => db.Save(It.IsAny<Order>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_ShouldConnectToDatabase_WhenDatabaseIsNotConnected()
        {
     
            var order = new Order { TotalAmount = 10 };
            _mockDatabase.Setup(db => db.IsConnected).Returns(false); 

       
            _processor.ProcessOrder(order);

            
            _mockDatabase.Verify(db => db.Connect(), Times.Once);
        }

        [Fact]
        public void ProcessOrder_ShouldSaveOrderAndReturnTrue_WhenAmountIsPositive()
        {
         
            var order = new Order { Id = 1, TotalAmount = 50 };

      
            var result = _processor.ProcessOrder(order);

       
            Assert.True(result);
            Assert.True(order.IsProcessed, "Флаг IsProcessed должен быть установлен в true");
            _mockDatabase.Verify(db => db.Save(order), Times.Once);
        }

        [Fact]
        public void ProcessOrder_ShouldNotSendEmail_WhenAmountIs100OrLess()
        {
        
            var order = new Order { Id = 1, TotalAmount = 100, CustomerEmail = "test@test.com" };

           
            _processor.ProcessOrder(order);

      
            _mockEmailService.Verify(
                email => email.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()),
                Times.Never);
        }

        [Fact]
        public void ProcessOrder_ShouldSendEmail_WhenAmountIsGreaterThan100()
        {
        
            var order = new Order { Id = 1, TotalAmount = 100.01m, CustomerEmail = "client@test.com" };

     
            _processor.ProcessOrder(order);

    
            _mockEmailService.Verify(
                email => email.SendOrderConfirmation("client@test.com", 1),
                Times.Once);
        }

        [Fact]
        public void ProcessOrder_ShouldReturnFalse_WhenDatabaseThrowsException()
        {
          
            var order = new Order { TotalAmount = 50 };
 
            _mockDatabase.Setup(db => db.Save(It.IsAny<Order>())).Throws(new Exception("DB Error"));

            // Act
            var result = _processor.ProcessOrder(order);

            // Assert
            Assert.False(result);
         
            Assert.False(order.IsProcessed);
        }
    }
}