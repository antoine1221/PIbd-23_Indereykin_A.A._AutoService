using Microsoft.Extensions.Logging;
using ProjectAutoService.Repositories;

namespace ProjectAutoService.Reports;

public sealed class PartsPdfReport(
    IPartUsageRepository usageRepository,
    ISparePartRepository sparePartRepository,
    ILogger<PartsPdfReport> logger)
{
    public void Generate(string path, DateTime day)
    {
        var date = DateTime.SpecifyKind(day.Date, DateTimeKind.Unspecified);
        logger.LogInformation("Формирование PDF об израсходованных запчастях: дата {Date:d}, файл {Path}", date, path);
        try
        {
            var end = date == DateTime.MaxValue.Date ? DateTime.MaxValue : date.AddDays(1).AddTicks(-1);
            var names = sparePartRepository.ReadSpareParts().ToDictionary(part => part.Id,
                part => string.IsNullOrWhiteSpace(part.VendorCode) ? part.PartName : $"{part.PartName} ({part.VendorCode})");
            var parts = usageRepository.ReadPartUsages(date, end)
                .Where(usage => usage.DateUsage.Date == date)
                .SelectMany(usage => usage.SparePartPartUsages)
                .GroupBy(line => line.SparePartId)
                .Select(group => (Name: names[group.Key], Count: group.Sum(line => (long)line.Count)))
                .OrderByDescending(part => part.Count)
                .ThenBy(part => part.Name)
                .ToList();

            var document = new PdfBuilder().AddHeader("Расход запчастей").AddText($"Дата: {date:dd.MM.yyyy}");
            if (parts.Count == 0)
                document.AddText("За выбранный день расход запчастей не зарегистрирован.");
            else
                document.AddPieChart("Распределение по количеству израсходованных запчастей", parts);
            ReportFile.Write(path, tempPath => document.Save(tempPath));
            logger.LogInformation("PDF об израсходованных запчастях сохранён: {Path}, позиций: {Count}", path, parts.Count);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Не удалось сформировать PDF за {Date:d}: {Path}", date, path);
            throw;
        }
    }
}
