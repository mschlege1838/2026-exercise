using System.Text.Json;
using TxModel;


// Init
var rand = new Random();

// Data
var locations = new string[]
{
    "STO-01",
    "STO-02",
    "STO-03",
    "STO-04",
    "STO-05"
};

var products = new string[]
{
    "Wireless Mouse",
    "USB-C Cable",
    "USB-A To C Cable",
    "Wireless Keyboard",
    "Power Strip"
};

var priceRange = new double[] { 1.0, 49.99 };

var oldNotFilalizedTxIds = new int[]
{
    rand.Next(),
    rand.Next()
};

var almostFinalizedTxIds = new int[]
{
    rand.Next(),
    rand.Next(),
    rand.Next(),
    rand.Next()
};

var finalizedTransientSnapshotTxIds = new int[]
{
    almostFinalizedTxIds[0],
    almostFinalizedTxIds[1]
};

var revokeTxIds = new int[]
{
    rand.Next(),
    rand.Next(),
    rand.Next()
};

var unRevokeTxIds = new int[]
{
    revokeTxIds[0]
};

var changeTxIds = new int[]
{
    rand.Next(),
    rand.Next(),
    rand.Next(),
    rand.Next(),
    rand.Next()
};

var changeTxIdsPreserveLast4 = new int[]
{
    rand.Next(),
    rand.Next()
};

var staySameTxIds = new int[]
{
    rand.Next(),
    rand.Next(),
    rand.Next(),
    rand.Next(),
    rand.Next(),
    rand.Next(),
    rand.Next()
};


// Util
string GetRandomItem(string[] items, string? exclude=null)
{
    string result;
    do
    {
        result = items[rand.Next(0, items.Length)];
    } while (exclude != null && result == exclude);
    return result;
}

double GetPrice()
{
    return double.Round(priceRange[0] + rand.NextDouble() * (priceRange[1] - priceRange[0]), 2);
}

string GetCCNum(string? preserveLast4=null)
{
    if (preserveLast4 != null && preserveLast4.Length < 4)
    {
        throw new ArgumentException($"Reference preserveLast4 number must be >= 4 characters: {preserveLast4}", "preserveLast4");
    }
    
    var num = new char[preserveLast4 == null ? 16 : 12];
    for (var i = 0; i < num.Length; ++i)
    {
        num[i] = Convert.ToChar(rand.Next(0x30, 0x3A));
    }
    var result = new string(num);
    return preserveLast4 == null ? result : result + preserveLast4.Substring(preserveLast4.Length - 4);
}

async Task WriteJson(string fname, object data)
{
    await using var stream = File.Create(fname);
    await JsonSerializer.SerializeAsync(stream, data, new JsonSerializerOptions()
    {
        WriteIndented = true
    });
}


// Generate
await WriteJson("mock-ctl.json", new Dictionary<string, int[]>
{
    ["oldNotFilalizedTxIds"] = oldNotFilalizedTxIds,
    ["almostFinalizedTxIds"] = almostFinalizedTxIds,
    ["revokeTxIds"] = revokeTxIds,
    ["unRevokeTxIds"] = unRevokeTxIds,
    ["finalizedTransientSnapshotTxIds"] = finalizedTransientSnapshotTxIds,
    ["changeTxIds"] = changeTxIds,
    ["changeTxIdsPreserveLast4"] = changeTxIdsPreserveLast4,
    ["staySameTxIds"] = staySameTxIds
});

// Initial
var transactions = new List<POSTransaction>();
foreach (var id in oldNotFilalizedTxIds.Union(almostFinalizedTxIds).Union(revokeTxIds).Union(changeTxIds).Union(changeTxIdsPreserveLast4).Union(staySameTxIds))
{
    DateTime timestamp;
    if (oldNotFilalizedTxIds.Contains(id))
    {
        timestamp = DateTime.Now.Add(new TimeSpan(-rand.Next(24, 48), -rand.Next(0, 60), -rand.Next(0, 60)));
    }
    else if (almostFinalizedTxIds.Contains(id))
    {
        timestamp = DateTime.Now.Add(new TimeSpan(-23, -59, -rand.Next(0, 30)));
    }
    else
    {
        timestamp = DateTime.Now.Add(new TimeSpan(-rand.Next(0, 21), -rand.Next(0, 60), -rand.Next(0, 60)));
    }
    
    transactions.Add(new()
    {
        TransactionId = id,
        CardNumber = GetCCNum(),
        LocationCode = GetRandomItem(locations),
        ProductName = GetRandomItem(products),
        Amount = GetPrice(),
        Timestamp = timestamp
    });
}

await WriteJson("mock-1.json", transactions);

// Update 1
// Drop finalized/revoked
var updatedTransactions = new List<POSTransaction>(
    from tx in transactions
    where !almostFinalizedTxIds.Contains(tx.TransactionId) &&
        !revokeTxIds.Contains(tx.TransactionId) &&
        !oldNotFilalizedTxIds.Contains(tx.TransactionId)
    select tx
);

// Process updates
foreach (var id in changeTxIds)
{
    var transaction = (from tx in updatedTransactions where tx.TransactionId == id select tx).First();
    transaction.CardNumber = GetCCNum();
    transaction.LocationCode = GetRandomItem(locations);
    transaction.ProductName = GetRandomItem(products);
    transaction.Amount = GetPrice();
}
foreach (var id in changeTxIdsPreserveLast4)
{
    var transaction = (from tx in updatedTransactions where tx.TransactionId == id select tx).First();
    transaction.CardNumber = GetCCNum(transaction.CardNumber);
    transaction.Amount = GetPrice();
}

await WriteJson("mock-2.json", updatedTransactions);

// Process unexpected updates
updatedTransactions.AddRange((from tx in transactions where unRevokeTxIds.Contains(tx.TransactionId) select tx));
updatedTransactions.AddRange((from tx in transactions where finalizedTransientSnapshotTxIds.Contains(tx.TransactionId) select tx));
await WriteJson("mock-3.json", updatedTransactions);