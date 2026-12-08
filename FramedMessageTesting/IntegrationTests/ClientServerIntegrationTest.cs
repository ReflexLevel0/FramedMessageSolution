using System.Diagnostics;
using System.Net;
using System.Text;
using FramedMessageClient;
using FramedMessageServer;
using FramedMessageServer.Context;
using FramedMessageServer.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace FramedMessageTesting.IntegrationTests;

public class ClientServerIntegrationTest
{
    private static async Task WaitUntilAsync(Func<Task> condition, int timeoutMs = 5000, int delay = 25)
    {
        var stopwatch = Stopwatch.StartNew();

        while (true)
        {
            try
            {
                await condition();
                return;
            }
            catch (Exception) when (stopwatch.Elapsed.TotalMilliseconds < timeoutMs)
            {
                await Task.Delay(delay);
            }
        }
    }
    
    [Fact]
    public async Task ClientSendsRecordFromFileAndServerReceivesIt()
    {
        // Arrange
        string recordString = "PAYMENT|12345|100.50|HRK";
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var encoding = Encoding.GetEncoding("iso-8859-2");
        var inputMemoryStream = new MemoryStream([0, (byte)recordString.Length, .. encoding.GetBytes(recordString)]);

        var transactions = new Mock<DbSet<Transaction>>();
        var dbContext = new Mock<IFramedMessageDbContext>();
        dbContext.Setup(d => d.Transactions).Returns(transactions.Object);
        dbContext.Setup(d => d.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        
        var ipAddress = IPAddress.Parse("127.0.0.1");
        var port = 12000; 
        var server = new MessageServer(dbContext.Object, ipAddress, port);
        var client = new MessageClient();
        
        // Act
        _ = Task.Run(() => server.StartAsync());
        var socket = await client.ConnectToServerAsync(ipAddress, port);
        await client.TransmitStreamAsync(socket, inputMemoryStream);
        socket.Close();
    
        // Assert
        string outputFileName =  "sample-output-utf8-1.txt";
        await WaitUntilAsync(async () =>
        {
            transactions.Verify(t => t.AddAsync(
                It.Is<Transaction>(x =>
                    x.TransactionType == "PAYMENT" &&
                    x.TransactionId == "12345" &&
                    x.Amount == 100.50m &&
                    x.Currency == "HRK"),
                It.IsAny<CancellationToken>()), Times.Once);
            dbContext.Verify(d => d.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        });

        await WaitUntilAsync(async () =>
        {
            Assert.True(File.Exists(outputFileName));
            string outputFileContents = await File.ReadAllTextAsync(outputFileName);
            Assert.True(string.CompareOrdinal(outputFileContents, recordString + '\n') == 0);
        });
    }
}