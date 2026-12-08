using System.Net;
using System.Net.Sockets;
using System.Text;
using FramedMessageCommon.Exceptions;
using FramedMessageServer;
using FramedMessageServer.Context;
using FramedMessageServer.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace FramedMessageTesting.FramedMessageServerTests;

public class ClientHandlerTests
{
    private async Task<Socket> GetTestServerSocket(string recordString)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var encoding = Encoding.GetEncoding("iso-8859-2");
        byte[] record = [0, (byte)recordString.Length, .. encoding.GetBytes(recordString)];

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;

        using var testClient = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var connectTask = testClient.ConnectAsync(IPAddress.Loopback, port);
        var serverSocket = await listener.AcceptSocketAsync();
        await connectTask;

        await testClient.SendAsync(record);
        testClient.Shutdown(SocketShutdown.Send);

        return serverSocket;
    }
    
    [Fact]
    public async Task HandleClientAsync_WhenDataValid_WritesToStreamAndDatabase()
    {
        // Arrange
        int clientId = 5;
        string recordString = "PAYMENT|12345|100.50|HRK";
        var transactions = new Mock<DbSet<Transaction>>();
        var outputStream = new MemoryStream();
        var serverSocket = await GetTestServerSocket(recordString);
        var dbContext = new Mock<IFramedMessageDbContext>();
        dbContext.Setup(d => d.Transactions).Returns(transactions.Object);
        dbContext.Setup(d => d.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Act
        var handler = new ClientHandler(clientId, serverSocket, dbContext.Object);
        await handler.HandleClientAsync(outputStream);

        // Assert
        transactions.Verify(t => t.AddAsync(
            It.Is<Transaction>(x =>
                x.TransactionType == "PAYMENT" &&
                x.TransactionId == "12345" &&
                x.Amount == 100.50m &&
                x.Currency == "HRK"),
            It.IsAny<CancellationToken>()), Times.Once);
        dbContext.Verify(d => d.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(recordString + "\n", Encoding.UTF8.GetString(outputStream.ToArray()));
    }

    [Fact]
    public async Task HandleClientAsync_WhenRecordInvalid_ThrowsMalformedRecordException()
    {
        // Arrange
        int clientId = 5;
        string recordString = "PAYMENT|12345|HRK";
        var transactions = new Mock<DbSet<Transaction>>();
        var outputStream = new MemoryStream();
        var serverSocket = await GetTestServerSocket(recordString);
        var dbContext = new Mock<IFramedMessageDbContext>();
        dbContext.Setup(d => d.Transactions).Returns(transactions.Object);
        dbContext.Setup(d => d.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Assert
        var handler = new ClientHandler(clientId, serverSocket, dbContext.Object);
        await Assert.ThrowsAsync<MalformedRecordException>(async () => 
            await handler.HandleClientAsync(outputStream));
        dbContext.Verify(d => d.Transactions.AddAsync(It.IsAny<Transaction>()), Times.Never);
        dbContext.Verify(d => d.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        Assert.True(string.IsNullOrEmpty(Encoding.UTF8.GetString(outputStream.ToArray())));
    }
}