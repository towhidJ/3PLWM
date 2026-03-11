using System;
using System.Collections.Generic;
using System.Text;

namespace Warehouse.Application.DTOs
{ // ─── AUTH ────────────────────────────────────────────────────
    public record LoginRequest(string Username, string Password);
    public record LoginResponse(string Token, string Role, int? TenantID, string FullName);
    public record RegisterUserRequest(
        string Username, string Password, string FullName,
        string Email, string Role, int? TenantID);

    public record UserResponseDto(
        int UserID, string Username, string? FullName,
        string? Email, string Role, int? TenantID,
        string? TenantName, bool IsActive, DateTime? LastLogin);

    public record AssignTenantDto(int? TenantID);

    // ─── TENANT ──────────────────────────────────────────────────
    public record TenantCreateDto(
        string TenantName, string? ContactPerson, string? ContactEmail,
        string? ContactPhone, string? Address,
        string BillingCycle, decimal FixedTakRate, decimal DailyTakRate,
        decimal SqFtRate, decimal InboundRate, decimal OutboundRate,
        decimal CreditLimit);

    public record TenantUpdateDto(
        string? TenantName, string? ContactPerson, string? ContactEmail,
        string? ContactPhone, decimal? FixedTakRate, decimal? DailyTakRate,
        decimal? SqFtRate, decimal? InboundRate, decimal? OutboundRate,
        decimal? CreditLimit, bool? IsActive);

    public record TenantResponseDto(
        int TenantID, string TenantName, string? ContactEmail,
        string? ContactPhone, string BillingCycle,
        decimal FixedTakRate, decimal DailyTakRate, decimal SqFtRate,
        decimal InboundRate, decimal OutboundRate, decimal CreditLimit,
        bool IsActive, DateTime CreatedAt,
        int UsedLocations, decimal TotalBalance);

    // ─── ZONE / LOCATION ─────────────────────────────────────────
    public record ZoneDto(int ZoneID, string ZoneName, string ZoneCode,
        decimal TotalSqFt, decimal UsedSqFt, decimal UtilizationPct);

    public record LocationCreateDto(
        int ZoneID, int TypeID, int? ParentLocationID,
        string LocationCode, string? AisleNo, string? RackNo, string? TakNo,
        decimal TotalSqFt, decimal? MaxWeightKG);

    public record LocationResponseDto(
        int LocationID, string LocationCode, string ZoneName,
        string TypeName, bool IsOccupied, string? CurrentTenantName,
        decimal TotalSqFt, DateTime? AllocationDate);

    // ─── ITEM MASTER ─────────────────────────────────────────────
    public record ItemCreateDto(
        int CategoryID, string ItemName, string? SKU, string? Barcode,
        string? Description, decimal? Weight_KG, string UOM,
        int ReorderLevel, bool ExpiryTracking, bool BatchTracking);

    public record ItemResponseDto(
        int ItemID, string ItemName, string? SKU, string? Barcode,
        string CategoryName, string UOM, int ReorderLevel,
        bool ExpiryTracking, int TotalStock, DateTime CreatedAt);

    // ─── INVENTORY ───────────────────────────────────────────────
    public record InventoryResponseDto(
        int InventoryID, string ItemName, string? SKU,
        string LocationCode, string ZoneName, string? BatchNo,
        string? ExpiryDate, int Quantity, int ReservedQty,
        int AvailableQty, string StockHealth); // OK|Alert|Critical

    public record StockAdjustDto(
        int ItemID, int LocationID, int Quantity,
        string? BatchNo, string Reason);

    // ─── INBOUND ─────────────────────────────────────────────────
    public record InboundOrderCreateDto(
        int TenantID, string? SupplierName, DateOnly? ExpectedDate,
        string? TruckNo, string? GatePassNo, string? Notes,
        List<InboundLineDto> Lines);

    public record InboundLineDto(
        int ItemID, int ExpectedQty,
        string? BatchNo, DateOnly? ExpiryDate);

    public record InboundScanDto(
        int LineID, int ScannedQty, int ActualLocationID,
        string? BatchNo, DateTime? ExpiryDate, string? QCStatus);

    public record InboundOrderResponseDto(
        int InboundOrderID, string OrderNo, string? SupplierName,
        string? ExpectedDate, string? ReceivedDate, string Status,
        int TotalItems, decimal InboundCharge, DateTime CreatedAt,
        List<InboundLineResponseDto> Lines);

    public record InboundLineResponseDto(
        int LineID, string ItemName, string? SKU,
        int ExpectedQty, int ReceivedQty, string? SuggestedLocation,
        string? ActualLocation, string QCStatus);

    // ─── OUTBOUND ────────────────────────────────────────────────
    public record OutboundOrderCreateDto(
        int TenantID, string? CustomerName, string? DeliveryAddress,
        DateOnly? ScheduledDate, string? Notes,
        List<OutboundLineDto> Lines);

    public record OutboundLineDto(int ItemID, int RequestedQty);

    public record PickListResponseDto(
        int OutboundOrderID, string OrderNo, string? CustomerName,
        List<PickListItemDto> PickItems, decimal TotalCharge);

    public record PickListItemDto(
        int LineID, int Sequence, string ItemName, string? SKU,
        string LocationCode, string ZoneName, string? AisleNo,
        string? RackNo, string? TakNo, string? BatchNo,
        string? ExpiryDate, int QuantityToPick);

    // ─── BILLING ─────────────────────────────────────────────────
    public record GenerateBillRequest(int TenantID, int Month, int Year);
    public record GenerateAllBillsRequest(int Month, int Year);

    public record BillingResponseDto(
        int BillID, string TenantName, int BillingMonth, int BillingYear,
        decimal StorageTotal, decimal InboundTotal, decimal OutboundTotal,
        decimal VASTotal, decimal Discount, decimal TaxAmount,
        decimal GrandTotal, decimal PaidAmount, string Status,
        bool SentToEmail, DateTime BillDate, DateTime DueDate,
        List<BillingLineDto> LineItems);

    public record BillingLineDto(
        string ChargeType, string? Description,
        decimal Quantity, decimal UnitRate, decimal Amount);

    public record PaymentDto(int BillID, decimal Amount, string? Notes);

    // ─── DASHBOARD ───────────────────────────────────────────────
    public record DashboardSummaryDto(
        int TotalActiveTenants, decimal MonthlyRevenue,
        int UtilizedLocations, int TotalLocations,
        decimal UtilizationPct, int ExpiryAlerts, int PendingInbound,
        int PendingOutbound, List<ZoneUtilDto> ZoneStats,
        List<ExpiryAlertDto> TopExpiryAlerts,
        List<RevenueChartDto> RevenueChart);

    public record ZoneUtilDto(string ZoneName, string ZoneCode,
        decimal UsedSqFt, decimal TotalSqFt, decimal Pct);

    public record ExpiryAlertDto(string ItemName, string? SKU,
        string? BatchNo, string TenantName, string ExpiryDate,
        int DaysLeft, int Quantity, string LocationCode);

    public record RevenueChartDto(string Label, decimal Storage,
        decimal Inbound, decimal Outbound, decimal VAS);

    // ─── TENANT PORTAL ───────────────────────────────────────────
    public record TenantDashboardDto(
        int TotalSKUs, int TotalQuantity, int TotalLocations,
        decimal CurrentMonthEstimate,
        List<ExpiryAlertDto> ExpiryAlerts,
        List<object> StockByZone,
        List<BillingResponseDto> RecentBills);

    // ─── LOCATION SUGGESTION ─────────────────────────────────────
    public record LocationSuggestionDto(
        int LocationID, string LocationCode, string ZoneName,
        decimal AvailableSqFt, string Reason, bool IsRecommended);

    // ─── VAS ─────────────────────────────────────────────────────
    public record VASCreateDto(
        int TenantID, int? RelatedOrderID, string ServiceType,
        string? Description, int Quantity, decimal UnitRate);

    // ─── PAGINATION ──────────────────────────────────────────────
    public record PagedResult<T>(
        List<T> Items, int TotalCount, int Page, int PageSize,
        int TotalPages);

    public record QueryParams(
        int Page = 1, int PageSize = 20,
        string? Search = null, string? SortBy = null,
        string? SortDir = "asc");
}