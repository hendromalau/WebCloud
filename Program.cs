using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;

var builder = WebApplication.CreateBuilder(args);

// Add logging and standard services
builder.Services.AddEndpointsApiExplorer();
builder.WebHost.UseUrls("http://localhost:5200");

var app = builder.Build();

app.UseRouting();

// ═══════════════════════════════════════════════════════════
//  Mock Cloud Visitor Data Store (In-Memory)
// ═══════════════════════════════════════════════════════════

var visitors = new List<CloudVisitorDto>
{
    // Visitor 1: Active visitor checking in today
    new CloudVisitorDto
    {
        VisitorId = "visitor-001",
        VisitorName = "Alexander Graham",
        DateFrom = DateTime.Today.AddHours(8),
        DateTo = DateTime.Today.AddHours(18),
        VehicleNo = "B1234XYZ",
        CardNo = "99001",
        HostName = "Manager Room",
        Purpose = "Contract Review",
        ContactNo = "+6281234567890",
        ICNo = "3171010101010001"
    },
    // Visitor 2: Active visitor with no checkout date yet
    new CloudVisitorDto
    {
        VisitorId = "visitor-002",
        VisitorName = "Marie Curie",
        DateFrom = DateTime.Today.AddHours(9),
        DateTo = DateTime.Today.AddHours(17),
        VehicleNo = "B5678ABC",
        CardNo = "99002",
        HostName = "Research Lab 1",
        Purpose = "Equipment Inspection",
        ContactNo = "+628777666555",
        ICNo = "3171020202020002"
    },
    // Visitor 3: Already checked out visitor (soft-deleted / checkout_time in the past)
    new CloudVisitorDto
    {
        VisitorId = "visitor-003",
        VisitorName = "Thomas Edison",
        DateFrom = DateTime.Today.AddDays(-1).AddHours(8),
        DateTo = DateTime.Today.AddDays(-1).AddHours(17),
        VehicleNo = "B8901DEF",
        CardNo = "99003",
        CheckInTime = DateTime.Today.AddDays(-1).AddHours(8).AddMinutes(5),
        CheckOutTime = DateTime.Today.AddDays(-1).AddHours(16).AddMinutes(55),
        HostName = "IT Server Room",
        Purpose = "Server Maintenance",
        ContactNo = "+628999888777",
        ICNo = "3171030303030003"
    }
};

// ═══════════════════════════════════════════════════════════
//  API Endpoints
// ═══════════════════════════════════════════════════════════

// GET /api/visitor/download - Get list of visitors for download
app.MapGet("/api/visitor/download", (ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("WebCloud");
    logger.LogInformation("WebCloud: Received request to download visitors. Returning {Count} records.", visitors.Count);
    return Results.Ok(visitors);
});

// POST /api/visitor/register - Register a new visitor on WebCloud
app.MapPost("/api/visitor/register", (CloudVisitorDto newVisitor, ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("WebCloud");
    logger.LogInformation("WebCloud: Registering new visitor {Name} with CardNo {CardNo}", newVisitor.VisitorName, newVisitor.CardNo);
    newVisitor.VisitorId = "visitor-" + Guid.NewGuid().ToString().Substring(0, 8);
    visitors.Add(newVisitor);
    return Results.Ok(new { success = true, visitor = newVisitor });
});

// POST /api/visitor/arrived - Check-in notification
app.MapPost("/api/visitor/arrived", (VisitorArrivedPayload payload, ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("WebCloud");
    logger.LogInformation("WebCloud: Received Check-In event for Visitor {VisitorId} at {Time}", payload.VisitorId, payload.ArrivalTime);
    
    var visitor = visitors.FirstOrDefault(v => v.VisitorId == payload.VisitorId);
    if (visitor != null)
    {
        if (DateTime.TryParse(payload.ArrivalTime, out var parsedTime))
        {
            visitor.CheckInTime = parsedTime;
        }
        else
        {
            visitor.CheckInTime = DateTime.Now;
        }
    }
    return Results.Ok(new { success = true, message = "Check-in received" });
});

// POST /api/visitor/left - Check-out notification
app.MapPost("/api/visitor/left", (VisitorLeftPayload payload, ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("WebCloud");
    logger.LogInformation("WebCloud: Received Check-Out event for Visitor {VisitorId} at {Time}", payload.VisitorId, payload.DepartureTime);

    var visitor = visitors.FirstOrDefault(v => v.VisitorId == payload.VisitorId);
    if (visitor != null)
    {
        if (DateTime.TryParse(payload.DepartureTime, out var parsedTime))
        {
            visitor.CheckOutTime = parsedTime;
        }
        else
        {
            visitor.CheckOutTime = DateTime.Now;
        }
    }
    return Results.Ok(new { success = true, message = "Check-out received" });
});

// GET /api/visitor/{id}/photo/{index} - Download visitor photo
app.MapGet("/api/visitor/{id}/photo/{index:int}", (string id, int index, ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("WebCloud");
    logger.LogInformation("WebCloud: Fetching photo {Index} for visitor {VisitorId}", index, id);

    // 1x1 blank JPEG bytes as fallback dummy photo
    byte[] jpegBytes = new byte[] {
        0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0x01, 0x01, 0x00, 0x60,
        0x00, 0x60, 0x00, 0x00, 0xFF, 0xDB, 0x00, 0x43, 0x00, 0x08, 0x06, 0x06, 0x07, 0x06, 0x05, 0x08,
        0x07, 0x07, 0x07, 0x09, 0x09, 0x08, 0x0A, 0x0C, 0x14, 0x0D, 0x0C, 0x0B, 0x0B, 0x0C, 0x19, 0x12,
        0x13, 0x0F, 0x14, 0x1D, 0x1A, 0x1F, 0x1E, 0x1D, 0x1A, 0x1C, 0x1C, 0x20, 0x24, 0x2E, 0x27, 0x20,
        0x22, 0x2C, 0x23, 0x1C, 0x1C, 0x28, 0x37, 0x29, 0x2C, 0x30, 0x31, 0x34, 0x34, 0x34, 0x1F, 0x27,
        0x39, 0x3D, 0x38, 0x32, 0x3C, 0x2E, 0x33, 0x34, 0x32, 0xFF, 0xC0, 0x00, 0x0B, 0x08, 0x00, 0x01,
        0x00, 0x01, 0x01, 0x01, 0x11, 0x00, 0xFF, 0xC4, 0x00, 0x14, 0x10, 0x01, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFF, 0xDA, 0x00, 0x08, 0x01,
        0x01, 0x00, 0x00, 0x3F, 0x00, 0x37, 0xFF, 0xD9
    };

    return Results.Bytes(jpegBytes, "image/jpeg");
});

// POST /api/lpr/activity - License plate activity
app.MapPost("/api/lpr/activity", (LprActivityPayload payload, ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("WebCloud");
    logger.LogInformation("WebCloud: Received LPR activity notification. Plate: {Plate}, Controller: {Controller}, Entry: {Entry}", 
        payload.VehicleNo, payload.Controller, payload.IsEntry);
    
    return Results.Ok(new { success = true, message = "LPR activity received" });
});

// POST /api/sync/push - Receive local transaction logs
app.MapPost("/api/sync/push", (TransactionPushPayload payload, ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("WebCloud");
    if (payload.Transactions != null)
    {
        logger.LogInformation("WebCloud: Received {Count} transaction logs for push sync.", payload.Transactions.Count);
        foreach (var tx in payload.Transactions)
        {
            logger.LogInformation("  [Tx] IDRow: {IdRow}, CardNo: {CardNo}, Event: {Event}, Controller: {Controller}", 
                tx.IdRow, tx.CardNo, tx.Transaction, tx.TrController);
        }
    }
    return Results.Ok(new { success = true, message = "Transactions synced successfully" });
});

// GET /api/sync/pull - Return mock card database updates/changes
app.MapGet("/api/sync/pull", (string since, ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("WebCloud");
    logger.LogInformation("WebCloud: Received request to pull card updates since {Since}", since);

    // Mock response containing:
    // 1. A new card holder (Bruce Wayne)
    // 2. A deleted card holder (Thomas Edison - CardNo 99003)
    var updates = new List<CardSyncDto>
    {
        new CardSyncDto
        {
            CardNo = "99101",
            Name = "Bruce Wayne",
            ExpiryDate = DateTime.Today.AddYears(1),
            AccessLevel = "1",
            DelState = false,
            UpdatedAt = DateTime.UtcNow
        },
        new CardSyncDto
        {
            CardNo = "99003",
            Name = "Thomas Edison",
            ExpiryDate = DateTime.Today.AddDays(-1),
            AccessLevel = "1",
            DelState = true,
            UpdatedAt = DateTime.UtcNow
        }
    };

    return Results.Ok(updates);
});

app.UseStaticFiles();

// Basic root route
app.MapGet("/", () => "Vault WebCloud Mock API is running on port 5200.");
app.MapFallbackToFile("index.html");

app.Run();

// ═══════════════════════════════════════════════════════════
//  Models and Payloads
// ═══════════════════════════════════════════════════════════

public class CloudVisitorDto
{
    public string VisitorId { get; set; } = string.Empty;
    public string VisitorName { get; set; } = string.Empty;
    public DateTime DateFrom { get; set; }
    public DateTime DateTo { get; set; }
    public string? VehicleNo { get; set; }
    public string? CardNo { get; set; }
    public DateTime? CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public string? HostName { get; set; }
    public string? Purpose { get; set; }
    public string? ContactNo { get; set; }
    public string? ICNo { get; set; }
}

public class VisitorArrivedPayload
{
    public string Action { get; set; } = string.Empty;
    public string VisitorId { get; set; } = string.Empty;
    public string ArrivalTime { get; set; } = string.Empty;
}

public class VisitorLeftPayload
{
    public string Action { get; set; } = string.Empty;
    public string VisitorId { get; set; } = string.Empty;
    public string DepartureTime { get; set; } = string.Empty;
}

public class LprActivityPayload
{
    public string Action { get; set; } = string.Empty;
    public int PropId { get; set; }
    public string VehicleNo { get; set; } = string.Empty;
    public bool IsEntry { get; set; }
    public string Controller { get; set; } = string.Empty;
}

public class TransactionPushPayload
{
    public List<TransactionSyncDto> Transactions { get; set; } = new();
}

public class TransactionSyncDto
{
    public long IdRow { get; set; }
    public string Id { get; set; } = string.Empty;
    public DateTime TrDateTime { get; set; }
    public string? CardNo { get; set; }
    public string? UnitNo { get; set; }
    public string? Transaction { get; set; }
    public string? TrCode { get; set; }
    public string? TrController { get; set; }
    public string? TrName { get; set; }
    public string? IsAlarm { get; set; }
    public string? TrPlateNo { get; set; }
    public string? TrSiteCode { get; set; }
}

public class CardSyncDto
{
    public string CardNo { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public string? AccessLevel { get; set; }
    public bool DelState { get; set; }
    public DateTime UpdatedAt { get; set; }
}
