using System;
using System.Collections.Generic;

namespace POMODORO.PPMS.Core.Entities
{
    public enum ImportConflictResolution
    {
        Abort = 0,
        Skip = 1,
        Merge = 2
    }

    public class ImportConflictItem
    {
        public string EntityType { get; set; }
        public string Key { get; set; }
        public string ExistingSummary { get; set; }
        public string IncomingSummary { get; set; }

        public ImportConflictItem()
        {
            EntityType = string.Empty;
            Key = string.Empty;
            ExistingSummary = string.Empty;
            IncomingSummary = string.Empty;
        }
    }

    public class ImportPreviewResult
    {
        public string PackageId { get; set; }
        public string PackageType { get; set; }
        public string SourceLabel { get; set; }
        public string ExportedAt { get; set; }
        public int SchemaVersion { get; set; }
        public int TotalIncomingItems { get; set; }
        public int NewRecordsCount { get; set; }
        public int DuplicateTransactionsSkipped { get; set; }
        public List<ImportConflictItem> Conflicts { get; set; }

        public ImportPreviewResult()
        {
            PackageId = string.Empty;
            PackageType = string.Empty;
            SourceLabel = string.Empty;
            ExportedAt = string.Empty;
            Conflicts = new List<ImportConflictItem>();
        }
    }

    public class ImportExecutionResult
    {
        public string Status { get; set; }
        public int RecordsApplied { get; set; }
        public int DuplicatesSkipped { get; set; }
        public int ConflictsSkipped { get; set; }
        public int ConflictsMerged { get; set; }
        public string Message { get; set; }

        public ImportExecutionResult()
        {
            Status = "Success";
            Message = string.Empty;
        }
    }

    public class AdminExportOptions
    {
        public bool IncludeAdminAuth { get; set; }
        public bool IncludeConfiguration { get; set; }
        public bool IncludeHolidays { get; set; }
        public bool IncludeWeekdaySchedules { get; set; }
        public bool IncludeTemplates { get; set; }
        public bool IncludeRewardPoints { get; set; }

        public AdminExportOptions()
        {
            IncludeAdminAuth = true;
            IncludeConfiguration = true;
            IncludeHolidays = true;
            IncludeWeekdaySchedules = true;
            IncludeTemplates = true;
            IncludeRewardPoints = true;
        }
    }

    public class ExchangeAdminAccountItem
    {
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string Salt { get; set; }
        public int IterationCount { get; set; }
        public string EmployeeCode { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Designation { get; set; }
        public string Email { get; set; }
        public string Mobile { get; set; }
    }

    public class ExchangeConfigItem
    {
        public string Key { get; set; }
        public string Value { get; set; }
        public string Description { get; set; }
    }

    public class ExchangeHolidayItem
    {
        public string HolidayDate { get; set; }
        public string Title { get; set; }
        public bool IsHalfDay { get; set; }
        public bool IsClosed { get; set; }
    }

    public class ExchangeShiftBreakItem
    {
        public int ShiftNumber { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
    }

    public class ExchangeWeekdayScheduleItem
    {
        public int DayOfWeek { get; set; }
        public int DailyTaskTargetMinutes { get; set; }
        public bool IsWorkingDay { get; set; }
        public List<ExchangeShiftBreakItem> Shifts { get; set; }
        public List<ExchangeShiftBreakItem> Breaks { get; set; }

        public ExchangeWeekdayScheduleItem()
        {
            Shifts = new List<ExchangeShiftBreakItem>();
            Breaks = new List<ExchangeShiftBreakItem>();
        }
    }

    public class ExchangeSubTaskItem
    {
        public string SubTaskName { get; set; }
        public int StandardTimeMinutes { get; set; }
        public int SortOrder { get; set; }
    }

    public class ExchangeTemplateItem
    {
        public string TemplateName { get; set; }
        public string Description { get; set; }
        public string TaskTypeName { get; set; }
        public List<ExchangeSubTaskItem> SubTasks { get; set; }

        public ExchangeTemplateItem()
        {
            SubTasks = new List<ExchangeSubTaskItem>();
        }
    }

    public class ExchangeRewardAdjustmentItem
    {
        public string ExternalTransactionId { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeFirstName { get; set; }
        public string EmployeeLastName { get; set; }
        public string Designation { get; set; }
        public int Points { get; set; }
        public string Reason { get; set; }
        public string CreatedAt { get; set; }
    }

    public class ExchangeTaskCompletionItem
    {
        public string ExternalTransactionId { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeFirstName { get; set; }
        public string EmployeeLastName { get; set; }
        public string FileReferenceNumber { get; set; }
        public string TaskTitle { get; set; }
        public string TaskTypeName { get; set; }
        public int StandardTimeMinutes { get; set; }
        public int ActualTimeMinutes { get; set; }
        public int PointsEarned { get; set; }
        public bool IsRework { get; set; }
        public string CompletedAt { get; set; }
    }

    public class ExchangePointLedgerItem
    {
        public string ExternalTransactionId { get; set; }
        public string EmployeeCode { get; set; }
        public string PointType { get; set; }
        public int Points { get; set; }
        public string Reason { get; set; }
        public string ReferenceType { get; set; }
        public string CreatedAt { get; set; }
    }

    public class ExchangeAchievementItem
    {
        public string ExternalTransactionId { get; set; }
        public string EmployeeCode { get; set; }
        public string AchievementName { get; set; }
        public string BadgeType { get; set; }
        public int EarlyCompletionPercent { get; set; }
        public string EarnedAt { get; set; }
    }

    public class ExchangeDailyPerformanceItem
    {
        public string ExternalTransactionId { get; set; }
        public string EmployeeCode { get; set; }
        public string PerformanceDate { get; set; }
        public double WorkHours { get; set; }
        public double WastedHours { get; set; }
        public double PerformanceScore { get; set; }
        public string AnimalRankName { get; set; }
    }

    public class ExchangePackage
    {
        public string PackageId { get; set; }
        public string PackageType { get; set; }
        public int SchemaVersion { get; set; }
        public string SourceLabel { get; set; }
        public string ExportedAt { get; set; }
        public List<ExchangeAdminAccountItem> AdminAccounts { get; set; }
        public List<ExchangeConfigItem> Configurations { get; set; }
        public List<ExchangeHolidayItem> Holidays { get; set; }
        public List<ExchangeWeekdayScheduleItem> WeekdaySchedules { get; set; }
        public List<ExchangeTemplateItem> Templates { get; set; }
        public List<ExchangeRewardAdjustmentItem> RewardAdjustments { get; set; }
        public List<ExchangeTaskCompletionItem> TaskCompletions { get; set; }
        public List<ExchangePointLedgerItem> PointLedgerEntries { get; set; }
        public List<ExchangeAchievementItem> Achievements { get; set; }
        public List<ExchangeDailyPerformanceItem> DailyPerformances { get; set; }

        public ExchangePackage()
        {
            PackageId = string.Empty;
            PackageType = string.Empty;
            SourceLabel = string.Empty;
            ExportedAt = string.Empty;
            AdminAccounts = new List<ExchangeAdminAccountItem>();
            Configurations = new List<ExchangeConfigItem>();
            Holidays = new List<ExchangeHolidayItem>();
            WeekdaySchedules = new List<ExchangeWeekdayScheduleItem>();
            Templates = new List<ExchangeTemplateItem>();
            RewardAdjustments = new List<ExchangeRewardAdjustmentItem>();
            TaskCompletions = new List<ExchangeTaskCompletionItem>();
            PointLedgerEntries = new List<ExchangePointLedgerItem>();
            Achievements = new List<ExchangeAchievementItem>();
            DailyPerformances = new List<ExchangeDailyPerformanceItem>();
        }
    }
}
