using FramedMessageServer.Entities;
using Microsoft.EntityFrameworkCore;

namespace FramedMessageServer.Context;

public interface IFramedMessageDbContext
{
    DbSet<Transaction> Transactions { get; set; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default(CancellationToken));
}