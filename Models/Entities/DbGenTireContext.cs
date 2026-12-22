using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace GenTireBarcode.Models.Entities;

public partial class DbGenTireContext : DbContext
{
    public DbGenTireContext(DbContextOptions<DbGenTireContext> options)
        : base(options)
    {
    }

    public virtual DbSet<BarcodeCompany> BarcodeCompanies { get; set; }

    public virtual DbSet<BarcodeUpload> BarcodeUploads { get; set; }

    public virtual DbSet<BarcodeUploadDetail> BarcodeUploadDetails { get; set; }

    public virtual DbSet<Brand> Brands { get; set; }

    public virtual DbSet<Company> Companies { get; set; }

    public virtual DbSet<InventoryItem> InventoryItems { get; set; }

    public virtual DbSet<SkuMaster> SkuMasters { get; set; }

    public virtual DbSet<StockDocument> StockDocuments { get; set; }

    public virtual DbSet<StockInReceipt> StockInReceipts { get; set; }

    public virtual DbSet<StockInReceiptLine> StockInReceiptLines { get; set; }

    public virtual DbSet<StockInScan> StockInScans { get; set; }

    public virtual DbSet<StockMovement> StockMovements { get; set; }

    public virtual DbSet<VDocUnitSummary> VDocUnitSummaries { get; set; }

    public virtual DbSet<VStockOnHand> VStockOnHands { get; set; }

    public virtual DbSet<VTireUnitOnHand> VTireUnitOnHands { get; set; }

    public virtual DbSet<Vendor> Vendors { get; set; }

    public virtual DbSet<Warehouse> Warehouses { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BarcodeCompany>(entity =>
        {
            entity.HasKey(e => e.CompanyId);

            entity.ToTable("barcode_company");

            entity.HasIndex(e => e.CompanyCode, "UQ_barcode_company_code").IsUnique();

            entity.Property(e => e.CompanyId).HasColumnName("company_id");
            entity.Property(e => e.BarcodeRuleCode)
                .HasMaxLength(50)
                .HasColumnName("barcode_rule_code");
            entity.Property(e => e.CompanyCode)
                .HasMaxLength(50)
                .HasColumnName("company_code");
            entity.Property(e => e.CompanyName)
                .HasMaxLength(200)
                .HasColumnName("company_name");
            entity.Property(e => e.IntakeMode)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("intake_mode");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true, "DF_barcode_company_active")
                .HasColumnName("is_active");
        });

        modelBuilder.Entity<BarcodeUpload>(entity =>
        {
            entity.HasKey(e => e.UploadId);

            entity.ToTable("barcode_upload");

            entity.Property(e => e.UploadId).HasColumnName("upload_id");
            entity.Property(e => e.CompanyId)
                .HasDefaultValue(1, "DF_barcode_upload_company_id")
                .HasColumnName("company_id");
            entity.Property(e => e.DocumentId).HasColumnName("document_id");
            entity.Property(e => e.FileName)
                .HasMaxLength(255)
                .HasColumnName("file_name");
            entity.Property(e => e.ImportedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF__barcode_u__impor__04E4BC85")
                .HasColumnName("imported_at");
            entity.Property(e => e.ImportedBy)
                .HasMaxLength(100)
                .HasColumnName("imported_by");
            entity.Property(e => e.PostedAt)
                .HasPrecision(0)
                .HasColumnName("posted_at");
            entity.Property(e => e.PostedBy)
                .HasMaxLength(100)
                .HasColumnName("posted_by");
            entity.Property(e => e.TotalQty).HasColumnName("total_qty");
            entity.Property(e => e.TotalRows).HasColumnName("total_rows");
            entity.Property(e => e.UploadStatus)
                .HasMaxLength(12)
                .IsUnicode(false)
                .HasDefaultValue("UPLOADED", "DF_barcode_upload_status")
                .HasColumnName("upload_status");
            entity.Property(e => e.VendorId).HasColumnName("vendor_id");
            entity.Property(e => e.WarehouseId)
                .HasDefaultValue(1, "DF_barcode_upload_warehouse_id")
                .HasColumnName("warehouse_id");

            entity.HasOne(d => d.Company).WithMany(p => p.BarcodeUploads)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_barcode_upload_company");

            entity.HasOne(d => d.Vendor).WithMany(p => p.BarcodeUploads)
                .HasForeignKey(d => d.VendorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_barcode_upload_vendor");

            entity.HasOne(d => d.Warehouse).WithMany(p => p.BarcodeUploads)
                .HasForeignKey(d => d.WarehouseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_barcode_upload_warehouse");
        });

        modelBuilder.Entity<BarcodeUploadDetail>(entity =>
        {
            entity.HasKey(e => e.DetailId);

            entity.ToTable("barcode_upload_detail");

            entity.HasIndex(e => e.Barcode, "IX_barcode_upload_detail_barcode");

            entity.HasIndex(e => e.DoNumber, "IX_barcode_upload_detail_do_number");

            entity.HasIndex(e => e.LoadId, "IX_barcode_upload_detail_load_id");

            entity.HasIndex(e => new { e.UploadId, e.RowNumber }, "UQ_barcode_upload_detail_row").IsUnique();

            entity.Property(e => e.DetailId).HasColumnName("detail_id");
            entity.Property(e => e.Barcode)
                .HasMaxLength(100)
                .HasColumnName("barcode");
            entity.Property(e => e.Descr)
                .HasMaxLength(500)
                .HasColumnName("descr");
            entity.Property(e => e.DoNumber)
                .HasMaxLength(100)
                .HasColumnName("do_number");
            entity.Property(e => e.Item)
                .HasMaxLength(100)
                .HasColumnName("item");
            entity.Property(e => e.LoadId)
                .HasMaxLength(50)
                .HasColumnName("load_id");
            entity.Property(e => e.Operator)
                .HasMaxLength(50)
                .HasColumnName("operator");
            entity.Property(e => e.Qty)
                .HasDefaultValue(1)
                .HasColumnName("qty");
            entity.Property(e => e.RowNumber).HasColumnName("row_number");
            entity.Property(e => e.Scantime)
                .HasMaxLength(50)
                .HasColumnName("scantime");
            entity.Property(e => e.Sn)
                .HasMaxLength(50)
                .HasColumnName("SN");
            entity.Property(e => e.UploadId).HasColumnName("upload_id");

            entity.HasOne(d => d.Upload).WithMany(p => p.BarcodeUploadDetails)
                .HasForeignKey(d => d.UploadId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_barcode_upload_detail_upload");
        });

        modelBuilder.Entity<Brand>(entity =>
        {
            entity.ToTable("brand");

            entity.HasIndex(e => e.BrandName, "UQ_brand_brand_name").IsUnique();

            entity.Property(e => e.BrandId).HasColumnName("brand_id");
            entity.Property(e => e.BrandName)
                .HasMaxLength(100)
                .HasColumnName("brand_name");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true, "DF_brand_is_active")
                .HasColumnName("is_active");
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.ToTable("company");

            entity.Property(e => e.CompanyId).HasColumnName("company_id");
            entity.Property(e => e.CompanyCode)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("company_code");
            entity.Property(e => e.CompanyName)
                .HasMaxLength(250)
                .HasColumnName("company_name");
            entity.Property(e => e.IsActive).HasColumnName("is_active");
        });

        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.HasKey(e => e.InventoryId);

            entity.ToTable("inventory_item");

            entity.HasIndex(e => e.Barcode, "UQ_inventory_item_barcode").IsUnique();

            entity.Property(e => e.InventoryId).HasColumnName("inventory_id");
            entity.Property(e => e.Barcode)
                .HasMaxLength(100)
                .HasColumnName("barcode");
            entity.Property(e => e.Brand)
                .HasMaxLength(100)
                .HasColumnName("brand");
            entity.Property(e => e.CompanyId).HasColumnName("company_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_inventory_item_created")
                .HasColumnName("created_at");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .HasColumnName("description");
            entity.Property(e => e.DotCode)
                .HasMaxLength(50)
                .HasColumnName("dot_code");
            entity.Property(e => e.Model)
                .HasMaxLength(200)
                .HasColumnName("model");
            entity.Property(e => e.ProductCode)
                .HasMaxLength(100)
                .HasColumnName("product_code");
            entity.Property(e => e.RowVer)
                .IsRowVersion()
                .IsConcurrencyToken()
                .HasColumnName("row_ver");
            entity.Property(e => e.SourceType)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("source_type");
            entity.Property(e => e.StockStatus)
                .HasMaxLength(12)
                .IsUnicode(false)
                .HasDefaultValue("IN_STOCK", "DF_inventory_item_status")
                .HasColumnName("stock_status");
            entity.Property(e => e.TireSize)
                .HasMaxLength(50)
                .HasColumnName("tire_size");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_inventory_item_updated")
                .HasColumnName("updated_at");
            entity.Property(e => e.UploadDetailId).HasColumnName("upload_detail_id");
            entity.Property(e => e.WarehouseId)
                .HasDefaultValue(1, "DF_inventory_item_warehouse_id")
                .HasColumnName("warehouse_id");

            entity.HasOne(d => d.Company).WithMany(p => p.InventoryItems)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_inventory_item_company");

            entity.HasOne(d => d.UploadDetail).WithMany(p => p.InventoryItems)
                .HasForeignKey(d => d.UploadDetailId)
                .HasConstraintName("FK_inventory_item_upload_detail");

            entity.HasOne(d => d.Warehouse).WithMany(p => p.InventoryItems)
                .HasForeignKey(d => d.WarehouseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_inventory_item_warehouse");
        });

        modelBuilder.Entity<SkuMaster>(entity =>
        {
            entity.HasKey(e => e.SkuId);

            entity.ToTable("sku_master");

            entity.HasIndex(e => new { e.BrandId, e.TireSize, e.Pattern }, "IX_sku_master_brand_size_pattern");

            entity.HasIndex(e => e.SkuCode, "UQ_sku_master_sku_code").IsUnique();

            entity.Property(e => e.SkuId).HasColumnName("sku_id");
            entity.Property(e => e.BrandId).HasColumnName("brand_id");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true, "DF_sku_master_is_active")
                .HasColumnName("is_active");
            entity.Property(e => e.IsEnable).HasColumnName("is_enable");
            entity.Property(e => e.Pattern)
                .HasMaxLength(100)
                .HasColumnName("pattern");
            entity.Property(e => e.ProductName)
                .HasMaxLength(250)
                .HasColumnName("product_name");
            entity.Property(e => e.SkuCode)
                .HasMaxLength(50)
                .HasColumnName("sku_code");
            entity.Property(e => e.TireSize)
                .HasMaxLength(50)
                .HasColumnName("tire_size");

            entity.HasOne(d => d.Brand).WithMany(p => p.SkuMasters)
                .HasForeignKey(d => d.BrandId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_sku_master_brand");
        });

        modelBuilder.Entity<StockDocument>(entity =>
        {
            entity.HasKey(e => e.DocumentId);

            entity.ToTable("stock_document");

            entity.HasIndex(e => e.DocumentNo, "UQ_stock_document_no").IsUnique();

            entity.Property(e => e.DocumentId).HasColumnName("document_id");
            entity.Property(e => e.CompanyId).HasColumnName("company_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_stock_document_created")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy)
                .HasMaxLength(100)
                .HasColumnName("created_by");
            entity.Property(e => e.DocumentDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_stock_document_date")
                .HasColumnName("document_date");
            entity.Property(e => e.DocumentNo)
                .HasMaxLength(50)
                .HasColumnName("document_no");
            entity.Property(e => e.DocumentStatus)
                .HasMaxLength(12)
                .IsUnicode(false)
                .HasDefaultValue("DRAFT", "DF_stock_document_status")
                .HasColumnName("document_status");
            entity.Property(e => e.DocumentType)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("document_type");
            entity.Property(e => e.PostedAt)
                .HasPrecision(0)
                .HasColumnName("posted_at");
            entity.Property(e => e.PostedBy)
                .HasMaxLength(100)
                .HasColumnName("posted_by");
            entity.Property(e => e.ReferenceNo)
                .HasMaxLength(100)
                .HasColumnName("reference_no");
            entity.Property(e => e.SourceType)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("source_type");
            entity.Property(e => e.WarehouseId).HasColumnName("warehouse_id");

            entity.HasOne(d => d.Company).WithMany(p => p.StockDocuments)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_stock_document_company");

            entity.HasOne(d => d.Warehouse).WithMany(p => p.StockDocuments)
                .HasForeignKey(d => d.WarehouseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_stock_document_warehouse");
        });

        modelBuilder.Entity<StockInReceipt>(entity =>
        {
            entity.HasKey(e => e.ReceiptId);

            entity.ToTable("stock_in_receipt");

            entity.Property(e => e.ReceiptId).HasColumnName("receipt_id");
            entity.Property(e => e.CompanyId).HasColumnName("company_id");
            entity.Property(e => e.ConfirmedAtUtc)
                .HasPrecision(0)
                .HasColumnName("confirmed_at_utc");
            entity.Property(e => e.CreatedAtUtc)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_stock_in_receipt_created_at")
                .HasColumnName("created_at_utc");
            entity.Property(e => e.DoNo)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("do_no");
            entity.Property(e => e.DocumentNo)
                .HasMaxLength(50)
                .HasColumnName("document_no");
            entity.Property(e => e.ReceiptDate).HasColumnName("receipt_date");
            entity.Property(e => e.TotalQuantity).HasColumnName("total_quantity");
            entity.Property(e => e.VendorId).HasColumnName("vendor_id");
            entity.Property(e => e.WarehouseId).HasColumnName("warehouse_id");

            entity.HasOne(d => d.Company).WithMany(p => p.StockInReceipts)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_stock_in_receipt_company");

            entity.HasOne(d => d.Vendor).WithMany(p => p.StockInReceipts)
                .HasForeignKey(d => d.VendorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_stock_in_receipt_vendor");

            entity.HasOne(d => d.Warehouse).WithMany(p => p.StockInReceipts)
                .HasForeignKey(d => d.WarehouseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_stock_in_receipt_warehouse");
        });

        modelBuilder.Entity<StockInReceiptLine>(entity =>
        {
            entity.HasKey(e => new { e.ReceiptId, e.SkuId });

            entity.ToTable("stock_in_receipt_line");

            entity.Property(e => e.ReceiptId).HasColumnName("receipt_id");
            entity.Property(e => e.SkuId).HasColumnName("sku_id");
            entity.Property(e => e.ExpectedQty).HasColumnName("expected_qty");

            entity.HasOne(d => d.Receipt).WithMany(p => p.StockInReceiptLines)
                .HasForeignKey(d => d.ReceiptId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_stock_in_receipt_line_receipt");

            entity.HasOne(d => d.Sku).WithMany(p => p.StockInReceiptLines)
                .HasForeignKey(d => d.SkuId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_stock_in_receipt_line_sku");
        });

        modelBuilder.Entity<StockInScan>(entity =>
        {
            entity.HasKey(e => e.ScanId);

            entity.ToTable("stock_in_scan");

            entity.HasIndex(e => new { e.ReceiptId, e.SkuId }, "IX_stock_in_scan_receipt_sku");

            entity.HasIndex(e => new { e.ReceiptId, e.Barcode }, "UQ_stock_in_scan_receipt_barcode").IsUnique();

            entity.Property(e => e.ScanId).HasColumnName("scan_id");
            entity.Property(e => e.Barcode)
                .HasMaxLength(100)
                .HasColumnName("barcode");
            entity.Property(e => e.DotCode)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("dot_code");
            entity.Property(e => e.ReceiptId).HasColumnName("receipt_id");
            entity.Property(e => e.ScannedAtUtc)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_stock_in_scan_scanned_at")
                .HasColumnName("scanned_at_utc");
            entity.Property(e => e.SkuId).HasColumnName("sku_id");

            entity.HasOne(d => d.StockInReceiptLine).WithMany(p => p.StockInScans)
                .HasForeignKey(d => new { d.ReceiptId, d.SkuId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_stock_in_scan_receipt_line");
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.HasKey(e => e.MovementId);

            entity.ToTable("stock_movement");

            entity.HasIndex(e => new { e.DocumentId, e.InventoryId }, "UQ_stock_movement_doc_inventory").IsUnique();

            entity.Property(e => e.MovementId).HasColumnName("movement_id");
            entity.Property(e => e.DocumentId).HasColumnName("document_id");
            entity.Property(e => e.InventoryId).HasColumnName("inventory_id");
            entity.Property(e => e.MovementType)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("movement_type");
            entity.Property(e => e.PerformedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_stock_movement_at")
                .HasColumnName("performed_at");
            entity.Property(e => e.PerformedBy)
                .HasMaxLength(100)
                .HasColumnName("performed_by");
            entity.Property(e => e.QtyChange).HasColumnName("qty_change");
            entity.Property(e => e.Remark)
                .HasMaxLength(500)
                .HasColumnName("remark");

            entity.HasOne(d => d.Document).WithMany(p => p.StockMovements)
                .HasForeignKey(d => d.DocumentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_stock_movement_document");

            entity.HasOne(d => d.Inventory).WithMany(p => p.StockMovements)
                .HasForeignKey(d => d.InventoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_stock_movement_inventory");
        });

        modelBuilder.Entity<VDocUnitSummary>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vDocUnitSummary");

            entity.Property(e => e.Brand).HasMaxLength(50);
            entity.Property(e => e.ProductCode).HasMaxLength(50);
            entity.Property(e => e.ProductName).HasMaxLength(200);
            entity.Property(e => e.TireSize).HasMaxLength(50);
        });

        modelBuilder.Entity<VStockOnHand>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vStockOnHand");

            entity.Property(e => e.Brand).HasMaxLength(50);
            entity.Property(e => e.MinQty).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.Pattern).HasMaxLength(50);
            entity.Property(e => e.ProductCode).HasMaxLength(50);
            entity.Property(e => e.ProductName).HasMaxLength(200);
            entity.Property(e => e.QtyOnHand).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.TireSize).HasMaxLength(50);
            entity.Property(e => e.Unit).HasMaxLength(20);
            entity.Property(e => e.UpdatedAt).HasPrecision(0);
            entity.Property(e => e.WarehouseCode).HasMaxLength(20);
            entity.Property(e => e.WarehouseName).HasMaxLength(100);
        });

        modelBuilder.Entity<VTireUnitOnHand>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vTireUnitOnHand");

            entity.Property(e => e.BarcodeKey).HasMaxLength(100);
            entity.Property(e => e.BarcodeRaw).HasMaxLength(100);
            entity.Property(e => e.Brand).HasMaxLength(50);
            entity.Property(e => e.DotCode).HasMaxLength(20);
            entity.Property(e => e.PartnerName).HasMaxLength(200);
            entity.Property(e => e.Pattern).HasMaxLength(50);
            entity.Property(e => e.ProductCode).HasMaxLength(50);
            entity.Property(e => e.ProductName).HasMaxLength(200);
            entity.Property(e => e.ReceiveDocNo).HasMaxLength(30);
            entity.Property(e => e.ReceivedAt).HasPrecision(0);
            entity.Property(e => e.RefNo).HasMaxLength(50);
            entity.Property(e => e.TireSize).HasMaxLength(50);
            entity.Property(e => e.WarehouseCode).HasMaxLength(20);
        });

        modelBuilder.Entity<Vendor>(entity =>
        {
            entity.ToTable("vendor");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.IsActive).HasColumnName("is_active");
            entity.Property(e => e.IsEnable).HasColumnName("is_enable");
            entity.Property(e => e.VendorName)
                .HasMaxLength(250)
                .HasColumnName("vendor_name");
        });

        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.HasKey(e => e.WarehouseId).HasName("PK__Warehous__2608AFF917D894F9");

            entity.ToTable("warehouse");

            entity.HasIndex(e => e.WarehouseCode, "UQ__Warehous__A25C5AA78DA9C7D7").IsUnique();

            entity.Property(e => e.WarehouseId).HasColumnName("warehouse_id");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true, "DF_Warehouse_IsActive")
                .HasColumnName("is_active");
            entity.Property(e => e.WarehouseCode)
                .HasMaxLength(20)
                .HasColumnName("warehouse_code");
            entity.Property(e => e.WarehouseName)
                .HasMaxLength(100)
                .HasColumnName("warehouse_name");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
