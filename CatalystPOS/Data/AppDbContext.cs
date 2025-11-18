using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CatalystPOS.Data;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<RepairOrder> RepairOrders => Set<RepairOrder>();
    public DbSet<RepairOrderItem> RepairOrderItems => Set<RepairOrderItem>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<Concern> Concerns => Set<Concern>();
    public DbSet<Inspection> Inspections => Set<Inspection>();
    public DbSet<InspectionItem> InspectionItems => Set<InspectionItem>();
    public DbSet<InspectionItemImage> InspectionItemImages => Set<InspectionItemImage>();
    public DbSet<Estimate> Estimates => Set<Estimate>();
    public DbSet<UserMapping> Users => Set<UserMapping>();
    public DbSet<Partner> Partners => Set<Partner>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<Sequence> Sequences => Set<Sequence>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<VehicleVinData> VehicleVinData => Set<VehicleVinData>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<PartApplication> PartApplications => Set<PartApplication>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<PurchaseOrderTracking> PurchaseOrderTrackings => Set<PurchaseOrderTracking>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationParticipant> ConversationParticipants => Set<ConversationParticipant>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageAttachment> MessageAttachments => Set<MessageAttachment>();
    public DbSet<MessageReadReceipt> MessageReadReceipts => Set<MessageReadReceipt>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ArchivedMessage> ArchivedMessages => Set<ArchivedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(b =>
        {
            b.Property(p => p.Email).HasMaxLength(320);
            b.Property(p => p.Phone).HasMaxLength(32);
            b.HasIndex(p => p.Email);
            b.HasMany(p => p.Vehicles).WithOne(v => v.Customer).HasForeignKey(v => v.CustomerId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(p => p.RepairOrders).WithOne(r => r.Customer).HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Vehicle>(b =>
        {
            b.Property(p => p.Vin).HasMaxLength(17);
            b.HasIndex(p => p.Vin).IsUnique();
            b.HasIndex(p => p.CustomerId);
            b.HasOne(v => v.VinData).WithOne(vd => vd.Vehicle).HasForeignKey<VehicleVinData>(vd => vd.VehicleId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VehicleVinData>(b =>
        {
            b.HasIndex(p => p.VehicleId).IsUnique();
            b.Property(p => p.EngineSize).HasPrecision(5, 2);
        });

        modelBuilder.Entity<RepairOrder>(b =>
        {
            b.Property(p => p.Number).HasMaxLength(64);
            b.HasIndex(p => p.Number).IsUnique();
            b.HasIndex(p => p.Status);
            b.HasIndex(p => p.OpenedAt);
            b.Property(p => p.RowVersion).IsRowVersion();
            b.HasOne(r => r.Customer).WithMany(c => c.RepairOrders).HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(r => r.Vehicle).WithMany(v => v.RepairOrders).HasForeignKey(r => r.VehicleId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(r => r.Items).WithOne(i => i.RepairOrder).HasForeignKey(i => i.RepairOrderId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(r => r.Estimates).WithOne(e => e.RepairOrder).HasForeignKey(e => e.RepairOrderId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(r => r.Jobs).WithOne(j => j.RepairOrder).HasForeignKey(j => j.RepairOrderId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(r => r.Concerns).WithOne(c => c.RepairOrder).HasForeignKey(c => c.RepairOrderId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(r => r.Inspections).WithOne(i => i.RepairOrder).HasForeignKey(i => i.RepairOrderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RepairOrderItem>(b =>
        {
            b.Property(p => p.Cost).HasPrecision(18, 2);
            b.Property(p => p.UnitPrice).HasPrecision(18, 2);
            b.Property(p => p.Discount).HasPrecision(5, 4); // 0-1 fraction
            b.HasOne(i => i.Job).WithMany(j => j.Items).HasForeignKey(i => i.JobId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Job>(b =>
        {
            b.HasIndex(p => p.RepairOrderId);
        });

        modelBuilder.Entity<Concern>(b =>
        {
            b.HasIndex(p => p.RepairOrderId);
        });

        modelBuilder.Entity<Inspection>(b =>
        {
            b.HasIndex(p => p.RepairOrderId);
            b.HasOne(i => i.Technician).WithMany().HasForeignKey(i => i.TechnicianId).OnDelete(DeleteBehavior.SetNull);
            b.HasMany(i => i.Items).WithOne(item => item.Inspection).HasForeignKey(item => item.InspectionId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InspectionItem>(b =>
        {
            b.HasIndex(p => p.InspectionId);
            b.HasMany(i => i.Images).WithOne(img => img.InspectionItem).HasForeignKey(img => img.InspectionItemId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InspectionItemImage>(b =>
        {
            b.HasIndex(p => p.InspectionItemId);
        });

        modelBuilder.Entity<Estimate>(b =>
        {
            b.Property(p => p.Total).HasPrecision(18, 2);
            b.Property(p => p.RowVersion).IsRowVersion();
            b.HasIndex(p => p.RepairOrderId);
        });

        modelBuilder.Entity<UserMapping>(b =>
        {
            b.HasIndex(p => p.CognitoSub).IsUnique();
            b.Property(p => p.Email).HasMaxLength(320);
        });

        modelBuilder.Entity<ApiKey>(b =>
        {
            b.HasIndex(p => p.KeyId).IsUnique();
            b.HasIndex(p => p.ExpiresAt);
        });

        modelBuilder.Entity<AuditLog>(b =>
        {
            b.HasIndex(p => new { p.Entity, p.EntityId, p.Timestamp });
        });

        modelBuilder.Entity<IdempotencyRecord>(b =>
        {
            b.HasIndex(p => p.Key).IsUnique();
            b.HasIndex(p => p.ExpiresAt);
        });

        modelBuilder.Entity<Setting>(b =>
        {
            b.HasIndex(p => p.Key).IsUnique();
        });

        modelBuilder.Entity<Employee>(b =>
        {
            b.Property(p => p.Email).HasMaxLength(320);
            b.HasIndex(p => p.Email).IsUnique();
        });

        modelBuilder.Entity<Appointment>(b =>
        {
            b.HasIndex(p => p.StartDateTime);
            b.HasIndex(p => p.EndDateTime);
            b.HasOne(a => a.Customer).WithMany().HasForeignKey(a => a.CustomerId).OnDelete(DeleteBehavior.SetNull);
            b.HasOne(a => a.Vehicle).WithMany().HasForeignKey(a => a.VehicleId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(a => a.Employee).WithMany().HasForeignKey(a => a.EmployeeId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Part>(b =>
        {
            b.Property(p => p.PartNumber).HasMaxLength(128);
            b.Property(p => p.Brand).HasMaxLength(128);
            b.Property(p => p.Description).HasMaxLength(512);
            b.Property(p => p.Location).HasMaxLength(128);
            b.Property(p => p.BinNumber).HasMaxLength(64);
            b.Property(p => p.QuantityOnHand).HasPrecision(18, 2);
            b.Property(p => p.ReorderPoint).HasPrecision(18, 2);
            b.Property(p => p.ReorderQuantity).HasPrecision(18, 2);
            b.Property(p => p.Cost).HasPrecision(18, 2);
            b.Property(p => p.RetailPrice).HasPrecision(18, 2);
            b.HasIndex(p => p.PartNumber);
            b.HasIndex(p => p.Brand);
            b.HasIndex(p => p.IsActive);
            b.HasMany(p => p.Applications).WithOne(a => a.Part).HasForeignKey(a => a.PartId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(p => p.Transactions).WithOne(t => t.Part).HasForeignKey(t => t.PartId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PartApplication>(b =>
        {
            b.Property(p => p.Make).HasMaxLength(128);
            b.Property(p => p.Model).HasMaxLength(128);
            b.Property(p => p.Engine).HasMaxLength(128);
            b.Property(p => p.Position).HasMaxLength(64);
            b.Property(p => p.Notes).HasMaxLength(512);
            b.HasIndex(p => p.PartId);
            b.HasIndex(p => new { p.Year, p.Make, p.Model });
        });

        modelBuilder.Entity<PurchaseOrder>(b =>
        {
            b.Property(p => p.Number).HasMaxLength(64);
            b.Property(p => p.SupplierName).HasMaxLength(256);
            b.Property(p => p.Reference).HasMaxLength(64);
            b.Property(p => p.Notes).HasMaxLength(1024);
            b.Property(p => p.TotalAmount).HasPrecision(18, 2);
            b.Property(p => p.Shipping).HasPrecision(18, 2);
            b.Property(p => p.Tax).HasPrecision(18, 2);
            b.HasIndex(p => p.Number).IsUnique();
            b.HasIndex(p => p.Status);
            b.HasIndex(p => p.OrderDate);
            b.HasIndex(p => p.RepairOrderId);
            b.HasMany(p => p.Items).WithOne(i => i.PurchaseOrder).HasForeignKey(i => i.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(p => p.TrackingNumbers).WithOne(t => t.PurchaseOrder).HasForeignKey(t => t.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(p => p.RepairOrder).WithMany().HasForeignKey(p => p.RepairOrderId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(p => p.Vendor).WithMany().HasForeignKey(p => p.VendorId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PurchaseOrderItem>(b =>
        {
            b.Property(p => p.QuantityOrdered).HasPrecision(18, 2);
            b.Property(p => p.QuantityReceived).HasPrecision(18, 2);
            b.Property(p => p.UnitCost).HasPrecision(18, 2);
            b.Property(p => p.Core).HasPrecision(18, 2);
            b.Property(p => p.TotalCost).HasPrecision(18, 2);
            b.HasIndex(p => p.PurchaseOrderId);
            b.HasIndex(p => p.PartId);
            b.HasOne(i => i.Part).WithMany().HasForeignKey(i => i.PartId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(i => i.RepairOrderItem).WithMany().HasForeignKey(i => i.RepairOrderItemId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<InventoryTransaction>(b =>
        {
            b.Property(p => p.Quantity).HasPrecision(18, 2);
            b.Property(p => p.Cost).HasPrecision(18, 2);
            b.Property(p => p.ReferenceNumber).HasMaxLength(128);
            b.Property(p => p.Notes).HasMaxLength(1024);
            b.HasIndex(p => p.PartId);
            b.HasIndex(p => p.TransactionType);
            b.HasIndex(p => p.Timestamp);
            b.HasOne(t => t.Part).WithMany(p => p.Transactions).HasForeignKey(t => t.PartId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Conversation>(b =>
        {
            b.HasIndex(p => p.Type);
            b.HasIndex(p => p.CreatedAt);
            b.HasMany(c => c.Participants).WithOne(p => p.Conversation).HasForeignKey(p => p.ConversationId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(c => c.Messages).WithOne(m => m.Conversation).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ConversationParticipant>(b =>
        {
            b.HasIndex(p => p.ConversationId);
            b.HasIndex(p => p.EmployeeId);
            b.HasIndex(p => new { p.ConversationId, p.EmployeeId }).IsUnique();
            b.HasOne(p => p.Employee).WithMany().HasForeignKey(p => p.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Message>(b =>
        {
            b.HasIndex(p => p.ConversationId);
            b.HasIndex(p => p.SenderId);
            b.HasIndex(p => p.CreatedAt);
            b.HasOne(m => m.Sender).WithMany().HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(m => m.Attachments).WithOne(a => a.Message).HasForeignKey(a => a.MessageId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(m => m.ReadReceipts).WithOne(r => r.Message).HasForeignKey(r => r.MessageId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MessageAttachment>(b =>
        {
            b.HasIndex(p => p.MessageId);
        });

        modelBuilder.Entity<MessageReadReceipt>(b =>
        {
            b.HasIndex(p => p.MessageId);
            b.HasIndex(p => p.EmployeeId);
            b.HasIndex(p => new { p.MessageId, p.EmployeeId }).IsUnique();
            b.HasOne(r => r.Employee).WithMany().HasForeignKey(r => r.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(b =>
        {
            b.HasIndex(p => p.EmployeeId);
            b.HasIndex(p => p.IsRead);
            b.HasIndex(p => p.CreatedAt);
            b.HasIndex(p => p.Type);
            b.HasOne(n => n.Employee).WithMany().HasForeignKey(n => n.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ArchivedMessage>(b =>
        {
            b.HasIndex(p => p.ConversationId);
            b.HasIndex(p => p.SenderId);
            b.HasIndex(p => p.CreatedAt);
            b.HasIndex(p => p.ArchivedAt);
        });

        modelBuilder.Entity<RepairOrderItem>(b =>
        {
            b.Property(p => p.Cost).HasPrecision(18, 2);
            b.Property(p => p.UnitPrice).HasPrecision(18, 2);
            b.Property(p => p.Discount).HasPrecision(5, 4); // 0-1 fraction
            b.Property(p => p.Core).HasPrecision(18, 2);
            b.HasIndex(p => p.PurchaseOrderId);
            b.HasOne(i => i.Job).WithMany(j => j.Items).HasForeignKey(i => i.JobId).OnDelete(DeleteBehavior.SetNull);
            b.HasOne(i => i.Part).WithMany().HasForeignKey(i => i.PartId).OnDelete(DeleteBehavior.SetNull);
            b.HasOne(i => i.PurchaseOrder).WithMany().HasForeignKey(i => i.PurchaseOrderId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Vendor>(b =>
        {
            b.Property(p => p.Name).HasMaxLength(256);
            b.Property(p => p.Phone).HasMaxLength(32);
            b.Property(p => p.Website).HasMaxLength(512);
            b.Property(p => p.AddressLine1).HasMaxLength(256);
            b.Property(p => p.AddressLine2).HasMaxLength(256);
            b.Property(p => p.City).HasMaxLength(128);
            b.Property(p => p.StateProvince).HasMaxLength(64);
            b.Property(p => p.PostalCode).HasMaxLength(32);
            b.Property(p => p.TaxId).HasMaxLength(64);
            b.Property(p => p.AccountRepFirstName).HasMaxLength(128);
            b.Property(p => p.AccountRepLastName).HasMaxLength(128);
            b.Property(p => p.AccountRepPhone).HasMaxLength(32);
            b.Property(p => p.AccountRepEmail).HasMaxLength(320);
            b.Property(p => p.NexpartNexLinkLogin).HasMaxLength(256);
            b.Property(p => p.NexpartNexLinkPassword).HasMaxLength(256);
            b.Property(p => p.MyPlace4PartsSellerId).HasMaxLength(128);
            b.Property(p => p.MyPlace4PartsBuyerId).HasMaxLength(128);
            b.Property(p => p.StoreNo).HasMaxLength(64);
            b.Property(p => p.Notes).HasMaxLength(2048);
            b.HasIndex(p => p.Name);
            b.HasIndex(p => p.IsActive);
        });

        modelBuilder.Entity<PurchaseOrderTracking>(b =>
        {
            b.Property(p => p.TrackingNumber).HasMaxLength(256);
            b.Property(p => p.Carrier).HasMaxLength(128);
            b.HasIndex(p => p.PurchaseOrderId);
        });
    }
}

public sealed class Customer
{
    public long Id { get; set; }
    [MaxLength(128)] public string FirstName { get; set; } = string.Empty;
    [MaxLength(128)] public string LastName { get; set; } = string.Empty;
    [MaxLength(320)] public string? Email { get; set; }
    [MaxLength(32)] public string? Phone { get; set; }
    [MaxLength(256)] public string? Address1 { get; set; }
    [MaxLength(256)] public string? Address2 { get; set; }
    [MaxLength(128)] public string? City { get; set; }
    [MaxLength(64)] public string? State { get; set; }
    [MaxLength(32)] public string? PostalCode { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<Vehicle> Vehicles { get; set; } = new();
    public List<RepairOrder> RepairOrders { get; set; } = new();
}

public sealed class Vehicle
{
    public long Id { get; set; }
    [MaxLength(17)] public string Vin { get; set; } = string.Empty;
    public int? Year { get; set; }
    [MaxLength(64)] public string? Make { get; set; }
    [MaxLength(64)] public string? Model { get; set; }
    [MaxLength(64)] public string? Trim { get; set; }
    public int? Mileage { get; set; }
    [MaxLength(16)] public string? Plate { get; set; }
    public long CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public List<RepairOrder> RepairOrders { get; set; } = new();
    public VehicleVinData? VinData { get; set; }
}

public sealed class VehicleVinData
{
    public long Id { get; set; }
    public long VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
    
    [MaxLength(128)] public string? Make { get; set; }
    [MaxLength(128)] public string? Model { get; set; }
    public int? Year { get; set; }
    [MaxLength(128)] public string? Trim { get; set; }
    [MaxLength(128)] public string? BodyType { get; set; }
    [MaxLength(128)] public string? EngineConfiguration { get; set; }
    [MaxLength(64)] public string? EngineCylinders { get; set; }
    public decimal? EngineSize { get; set; }
    [MaxLength(128)] public string? EngineModel { get; set; }
    [MaxLength(128)] public string? DriveType { get; set; }
    [MaxLength(128)] public string? Transmission { get; set; }
    [MaxLength(128)] public string? FuelType { get; set; }
    [MaxLength(128)] public string? GVWR { get; set; }
    [MaxLength(128)] public string? PlantCountry { get; set; }
    [MaxLength(256)] public string? ManufacturerName { get; set; }
    [MaxLength(128)] public string? Series { get; set; }
    [MaxLength(128)] public string? VehicleType { get; set; }
    [MaxLength(64)] public string? Doors { get; set; }
    [MaxLength(128)] public string? BedType { get; set; }
    [MaxLength(128)] public string? CabType { get; set; }
    
    public DateTimeOffset DecodedAt { get; set; } = DateTimeOffset.UtcNow;
}

public enum RepairOrderStatus
{
    New,
    Estimates,
    Approved,
    InProgress,
    Done,
    Closed
}

public sealed class RepairOrder
{
    public long Id { get; set; }
    [MaxLength(64)] public string Number { get; set; } = string.Empty;
    public RepairOrderStatus Status { get; set; } = RepairOrderStatus.New;
    public long CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public long VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
    public long? AdvisorId { get; set; }
    public DateTimeOffset OpenedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ClosedAt { get; set; }
    public int? MileageIn { get; set; }
    public int? MileageOut { get; set; }
    public string? Notes { get; set; }
    public byte[]? RowVersion { get; set; }

    public List<RepairOrderItem> Items { get; set; } = new();
    public List<Estimate> Estimates { get; set; } = new();
    public List<Job> Jobs { get; set; } = new();
    public List<Concern> Concerns { get; set; } = new();
    public List<Inspection> Inspections { get; set; } = new();
}

public enum RepairOrderItemType
{
    Labor,
    Part,
    Fee
}

public sealed class RepairOrderItem
{
    public long Id { get; set; }
    public long RepairOrderId { get; set; }
    public RepairOrder? RepairOrder { get; set; }
    public long? JobId { get; set; }
    public Job? Job { get; set; }
    public long? PartId { get; set; }
    public Part? Part { get; set; }
    public long? PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    public RepairOrderItemType Type { get; set; }
    public RepairOrderItemStatus Status { get; set; } = RepairOrderItemStatus.Pending;
    [MaxLength(64)] public string? Code { get; set; }
    [MaxLength(128)] public string? Brand { get; set; }
    [MaxLength(512)] public string Description { get; set; } = string.Empty;
    public decimal Qty { get; set; }
    [Precision(18, 2)] public decimal? Cost { get; set; }
    [Precision(18, 2)] public decimal UnitPrice { get; set; }
    [Precision(18, 2)] public decimal Core { get; set; }
    [Precision(5, 4)] public decimal? Discount { get; set; } // 0..1
}

public sealed class Job
{
    public long Id { get; set; }
    public long RepairOrderId { get; set; }
    public RepairOrder? RepairOrder { get; set; }
    [MaxLength(512)] public string Description { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    
    public List<RepairOrderItem> Items { get; set; } = new();
}

public sealed class Concern
{
    public long Id { get; set; }
    public long RepairOrderId { get; set; }
    public RepairOrder? RepairOrder { get; set; }
    [MaxLength(512)] public string Description { get; set; } = string.Empty;
    [MaxLength(512)] public string? Cause { get; set; }
    [MaxLength(512)] public string? Correction { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
}

public sealed class Inspection
{
    public long Id { get; set; }
    public long RepairOrderId { get; set; }
    public RepairOrder? RepairOrder { get; set; }
    [MaxLength(256)] public string Name { get; set; } = string.Empty;
    [MaxLength(512)] public string? Description { get; set; }
    public long? TemplateId { get; set; }
    public long? TechnicianId { get; set; }
    public Employee? Technician { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public List<InspectionItem> Items { get; set; } = new();
}

public enum InspectionItemStatus
{
    NotInspectedYet = 0,
    OK = 1,
    NeedsAttention = 2,
    CriticalIssue = 3,
    NotApplicable = 4
}

public sealed class InspectionItem
{
    public long Id { get; set; }
    public long InspectionId { get; set; }
    public Inspection? Inspection { get; set; }
    [MaxLength(256)] public string Name { get; set; } = string.Empty;
    [MaxLength(256)] public string? GroupName { get; set; }
    public InspectionItemStatus Status { get; set; } = InspectionItemStatus.NotInspectedYet;
    [MaxLength(1000)] public string? TechnicianNote { get; set; }
    [MaxLength(1000)] public string? ServiceRecommendation { get; set; }
    public bool IsCompleted { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public List<InspectionItemImage> Images { get; set; } = new();
}

public sealed class InspectionItemImage
{
    public long Id { get; set; }
    public long InspectionItemId { get; set; }
    public InspectionItem? InspectionItem { get; set; }
    [MaxLength(512)] public string FilePath { get; set; } = string.Empty;
    [MaxLength(256)] public string? FileName { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public enum EstimateStatus
{
    Draft,
    Proposed,
    Approved,
    Rejected
}

public sealed class Estimate
{
    public long Id { get; set; }
    public long RepairOrderId { get; set; }
    public RepairOrder? RepairOrder { get; set; }
    [MaxLength(128)] public string Title { get; set; } = string.Empty;
    public EstimateStatus Status { get; set; } = EstimateStatus.Draft;
    [Precision(18, 2)] public decimal Total { get; set; }
    public byte[]? RowVersion { get; set; }
}

public sealed class UserMapping
{
    public long Id { get; set; }
    [MaxLength(64)] public string CognitoSub { get; set; } = string.Empty;
    [MaxLength(320)] public string Email { get; set; } = string.Empty;
    [MaxLength(32)] public string Role { get; set; } = "Advisor"; // Owner|Advisor|Tech
}

public sealed class Partner
{
    public long Id { get; set; }
    [MaxLength(128)] public string Name { get; set; } = string.Empty;
    [MaxLength(64)] public string KeyId { get; set; } = string.Empty;
    [MaxLength(256)] public string SecretHash { get; set; } = string.Empty;
    [MaxLength(32)] public string Status { get; set; } = "Active";
}

public sealed class ApiKey
{
    public long Id { get; set; }
    [MaxLength(64)] public string KeyId { get; set; } = string.Empty;
    [MaxLength(256)] public string SecretHash { get; set; } = string.Empty;
    public long? CreatedByUserId { get; set; }
    [MaxLength(256)] public string? Scopes { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

public sealed class AuditLog
{
    public long Id { get; set; }
    [MaxLength(32)] public string ActorType { get; set; } = string.Empty;
    public long? ActorId { get; set; }
    [MaxLength(64)] public string Action { get; set; } = string.Empty;
    [MaxLength(64)] public string Entity { get; set; } = string.Empty;
    public long EntityId { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string? MetadataJson { get; set; }
}

public sealed class IdempotencyRecord
{
    public long Id { get; set; }
    [MaxLength(64)] public string Key { get; set; } = string.Empty;
    [MaxLength(64)] public string RequestHashSha256 { get; set; } = string.Empty;
    public string ResponseJson { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Sequence
{
    [Key] [MaxLength(64)] public string Name { get; set; } = string.Empty;
    public long Value { get; set; }
}

public sealed class Setting
{
    [Key] [MaxLength(128)] public string Key { get; set; } = string.Empty;
    [MaxLength(512)] public string Value { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public enum AppointmentStatus
{
    Scheduled,
    Confirmed,
    InProgress,
    Completed,
    Cancelled
}

public enum AppointmentType
{
    New,
    FollowUp,
    Custom
}

public enum AppointmentLabel
{
    None,
    Inspection,
    Service,
    Repair,
    Warranty,
    Recall,
    Maintenance,
    Diagnostic,
    Estimate,
    Pickup,
    Delivery
}

public enum EmployeeRole
{
    Admin,
    Tech,
    ServiceAdvisor
}

public sealed class Employee
{
    public long Id { get; set; }
    [MaxLength(128)] public string FirstName { get; set; } = string.Empty;
    [MaxLength(128)] public string LastName { get; set; } = string.Empty;
    [MaxLength(320)] public string Email { get; set; } = string.Empty;
    [MaxLength(32)] public string? Phone { get; set; }
    [MaxLength(256)] public string? PasswordHash { get; set; }
    public EmployeeRole? Role { get; set; }
    public bool IsActive { get; set; } = true;
    public string? PermissionsJson { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class EmployeePermissions
{
    public bool CustomersEnabled { get; set; }
    public bool CustomersCanMessage { get; set; }
    public bool CustomersCanExport { get; set; }
    public bool CustomersCanPostRO { get; set; }
    public bool CustomersCanUnpostRO { get; set; }
    public bool CustomersCanChangeTechOnPostedRO { get; set; }
    public bool CustomersCanConfigureAR { get; set; }

    public bool JobBoardEnabled { get; set; }
    public bool JobBoardCanViewAllActiveRO { get; set; }
    public bool JobBoardCanDeleteRestoreRO { get; set; }

    public bool EstimateEnabled { get; set; }
    public bool EstimateCanViewDollars { get; set; }

    public bool WorkInProgressEnabled { get; set; }
    public bool WorkInProgressCanMarkROComplete { get; set; }
    public bool WorkInProgressCanEditTechClocks { get; set; }

    public bool PaymentsEnabled { get; set; }
    public bool PaymentsCanRefundVoid { get; set; }
    public bool PaymentsCanAdjustDate { get; set; }
    public bool PaymentsCanSendToAR { get; set; }

    public bool CashDrawerEnabled { get; set; }

    public bool FinanceEnabled { get; set; }
    public bool FinanceCanViewCapital { get; set; }
    public bool FinanceCanEditAccountDetails { get; set; }

    public bool ReportsEnabled { get; set; }
    public bool ReportsCanViewFinancial { get; set; }
    public bool ReportsCanViewEmployee { get; set; }
    public bool ReportsCanCreateTimeCards { get; set; }
    public bool ReportsCanViewCommissions { get; set; }
    public bool ReportsCanViewCustomer { get; set; }
    public bool ReportsCanViewParts { get; set; }

    public bool InventoryEnabled { get; set; }
    public bool InventoryCanEdit { get; set; }
    public bool InventoryCanAdjust { get; set; }
    public bool InventoryCanDeleteParts { get; set; }
    public bool InventoryCanManagePOs { get; set; }
    public bool InventoryCanBulkChanges { get; set; }

    public bool OrdersEnabled { get; set; }
    public bool OrdersCanDelete { get; set; }

    public bool VendorsEnabled { get; set; }
    public bool CannedJobsEnabled { get; set; }
    public bool InspectionsEnabled { get; set; }
    public bool EmployeesEnabled { get; set; }
    public bool ShopSettingsEnabled { get; set; }
}

public sealed class Appointment
{
    public long Id { get; set; }
    public AppointmentType Type { get; set; } = AppointmentType.New;
    public AppointmentLabel Label { get; set; } = AppointmentLabel.None;
    public long? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public long? VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
    public long? RepairOrderId { get; set; }
    public RepairOrder? RepairOrder { get; set; }
    public long? EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateTimeOffset StartDateTime { get; set; }
    public DateTimeOffset EndDateTime { get; set; }
    [MaxLength(256)] public string? EventTitle { get; set; }
    [MaxLength(256)] public string Description { get; set; } = string.Empty;
    [MaxLength(1024)] public string? Details { get; set; }
    [MaxLength(1024)] public string? Notes { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    
    // Legacy property for backward compatibility
    [NotMapped]
    public DateTimeOffset ScheduledAt
    {
        get => StartDateTime;
        set => StartDateTime = value;
    }
    
    [NotMapped]
    public DateTimeOffset? CompletedAt
    {
        get => EndDateTime == default ? null : EndDateTime;
        set => EndDateTime = value ?? default;
    }
}

public enum InventoryTransactionType
{
    Receive,
    Issue,
    Adjust,
    Return
}

public enum PurchaseOrderStatus
{
    Pending,
    PartiallyReceived,
    Received,
    Cancelled
}

public enum RepairOrderItemStatus
{
    Pending,
    Staged,
    Ordered,
    Received
}

public sealed class Part
{
    public long Id { get; set; }
    [MaxLength(128)] public string PartNumber { get; set; } = string.Empty;
    [MaxLength(128)] public string Brand { get; set; } = string.Empty;
    [MaxLength(512)] public string Description { get; set; } = string.Empty;
    [Precision(18, 2)] public decimal QuantityOnHand { get; set; }
    [Precision(18, 2)] public decimal ReorderPoint { get; set; }
    [Precision(18, 2)] public decimal ReorderQuantity { get; set; }
    [Precision(18, 2)] public decimal Cost { get; set; }
    [Precision(18, 2)] public decimal RetailPrice { get; set; }
    [MaxLength(128)] public string? Location { get; set; }
    [MaxLength(64)] public string? BinNumber { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsObsolete { get; set; } = false;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<PartApplication> Applications { get; set; } = new();
    public List<InventoryTransaction> Transactions { get; set; } = new();
}

public sealed class PartApplication
{
    public long Id { get; set; }
    public long PartId { get; set; }
    public Part? Part { get; set; }
    public int? Year { get; set; }
    [MaxLength(128)] public string? Make { get; set; }
    [MaxLength(128)] public string? Model { get; set; }
    [MaxLength(128)] public string? Engine { get; set; }
    [MaxLength(64)] public string? Position { get; set; }
    [MaxLength(512)] public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class PurchaseOrder
{
    public long Id { get; set; }
    [MaxLength(64)] public string Number { get; set; } = string.Empty;
    [MaxLength(256)] public string SupplierName { get; set; } = string.Empty;
    public long? RepairOrderId { get; set; }
    public RepairOrder? RepairOrder { get; set; }
    [MaxLength(64)] public string? Reference { get; set; }
    public long? VendorId { get; set; }
    public Vendor? Vendor { get; set; }
    public DateTimeOffset OrderDate { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExpectedDate { get; set; }
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Pending;
    [Precision(18, 2)] public decimal TotalAmount { get; set; }
    [Precision(18, 2)] public decimal Shipping { get; set; }
    [Precision(18, 2)] public decimal Tax { get; set; }
    [MaxLength(1024)] public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<PurchaseOrderItem> Items { get; set; } = new();
    public List<PurchaseOrderTracking> TrackingNumbers { get; set; } = new();
}

public sealed class PurchaseOrderItem
{
    public long Id { get; set; }
    public long PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    public long PartId { get; set; }
    public Part? Part { get; set; }
    public long? RepairOrderItemId { get; set; }
    public RepairOrderItem? RepairOrderItem { get; set; }
    [Precision(18, 2)] public decimal QuantityOrdered { get; set; }
    [Precision(18, 2)] public decimal QuantityReceived { get; set; }
    [Precision(18, 2)] public decimal UnitCost { get; set; }
    [Precision(18, 2)] public decimal Core { get; set; }
    [Precision(18, 2)] public decimal TotalCost { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InventoryTransaction
{
    public long Id { get; set; }
    public long PartId { get; set; }
    public Part? Part { get; set; }
    public InventoryTransactionType TransactionType { get; set; }
    [Precision(18, 2)] public decimal Quantity { get; set; }
    [Precision(18, 2)] public decimal Cost { get; set; }
    [MaxLength(128)] public string? ReferenceNumber { get; set; }
    public long? UserId { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    [MaxLength(1024)] public string? Notes { get; set; }
}

public sealed class Vendor
{
    public long Id { get; set; }
    [MaxLength(256)] public string Name { get; set; } = string.Empty;
    [MaxLength(32)] public string? Phone { get; set; }
    [MaxLength(512)] public string? Website { get; set; }
    [MaxLength(256)] public string? AddressLine1 { get; set; }
    [MaxLength(256)] public string? AddressLine2 { get; set; }
    [MaxLength(128)] public string? City { get; set; }
    [MaxLength(64)] public string? StateProvince { get; set; }
    [MaxLength(32)] public string? PostalCode { get; set; }
    [MaxLength(64)] public string? TaxId { get; set; }
    [MaxLength(128)] public string? AccountRepFirstName { get; set; }
    [MaxLength(128)] public string? AccountRepLastName { get; set; }
    [MaxLength(32)] public string? AccountRepPhone { get; set; }
    [MaxLength(320)] public string? AccountRepEmail { get; set; }
    [MaxLength(256)] public string? NexpartNexLinkLogin { get; set; }
    [MaxLength(256)] public string? NexpartNexLinkPassword { get; set; }
    [MaxLength(128)] public string? MyPlace4PartsSellerId { get; set; }
    [MaxLength(128)] public string? MyPlace4PartsBuyerId { get; set; }
    [MaxLength(64)] public string? StoreNo { get; set; }
    [MaxLength(2048)] public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class PurchaseOrderTracking
{
    public long Id { get; set; }
    public long PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    [MaxLength(256)] public string TrackingNumber { get; set; } = string.Empty;
    [MaxLength(128)] public string? Carrier { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}



