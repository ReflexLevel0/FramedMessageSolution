using System;
using System.Collections.Generic;

namespace FramedMessageServer.Entities;

public partial class Transaction
{
    public string? TransactionType { get; set; }

    public string TransactionId { get; set; } = null!;

    public decimal? Amount { get; set; }

    public string? Currency { get; set; }
}
