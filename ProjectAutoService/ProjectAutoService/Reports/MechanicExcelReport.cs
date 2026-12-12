using Microsoft.Extensions.Logging;
using ProjectAutoService.Repositories;

namespace ProjectAutoService.Reports;

public sealed class MechanicExcelReport(
    IMechanicRepository mechanics, IServiceOrderRepository orders, IPartUsageRepository usages,
    IServiceWorkRepository works, ISparePartRepository parts, ILogger<MechanicExcelReport> logger)
{
    private sealed record Operation(DateTime Date, string Kind, int Id, string? Work, int? Volume, string? Part, int? Quantity);

    public void Generate(string path, int mechanicId, DateTime from, DateTime to)
    {
        logger.LogInformation("Excel: механик {MechanicId}, период {From:d} — {To:d}, файл {Path}", mechanicId, from, to, path);
        try
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Выберите путь для сохранения отчёта.");
            if (mechanicId <= 0) throw new ArgumentException("Выберите механика.");
            var start = DateTime.SpecifyKind(from.Date, DateTimeKind.Unspecified);
            var lastDay = DateTime.SpecifyKind(to.Date, DateTimeKind.Unspecified);
            if (start > lastDay) throw new ArgumentException("Дата окончания периода раньше даты начала.");
            var end = lastDay == DateTime.MaxValue.Date ? DateTime.MaxValue : lastDay.AddDays(1).AddTicks(-1);
            var mechanic = mechanics.ReadMechanicById(mechanicId);
            var workNames = works.ReadServiceWorks().ToDictionary(x => x.Id, x => x.WorkName);
            var partNames = parts.ReadSpareParts().ToDictionary(x => x.Id, x => $"{x.PartName} ({x.VendorCode})");

            var orderRows = orders.ReadServiceOrders(start, end, mechanicId: mechanicId)
                .Select(x => new Operation(x.OrderDate, "Заказ", x.Id, workNames[x.ServiceWorkId], x.WorkVolume, partNames[x.SparePartId], null));
            var usageRows = usages.ReadPartUsages(start, end, mechanicId: mechanicId)
                .SelectMany(x => x.SparePartPartUsages.OrderBy(p => p.Id)
                    .Select(p => new Operation(x.DateUsage, "Расход", x.Id, null, null, partNames[p.SparePartId], p.Count)));
            var rows = orderRows.Concat(usageRows).OrderBy(x => x.Date).ThenBy(x => x.Kind).ThenBy(x => x.Id).ToList();
            var ordersCount = rows.Count(x => x.Volume.HasValue);
            var usagesCount = rows.Where(x => x.Quantity.HasValue).Select(x => x.Id).Distinct().Count();
            var volume = rows.Sum(x => (long)(x.Volume ?? 0));
            var quantity = rows.Sum(x => (long)(x.Quantity ?? 0));

            var builder = new ExcelBuilder(22, 17, 31, 16, 37, 17);
            builder.AddTitle("Операции механика");
            builder.AddText($"Механик: {mechanic.FullName}   •   Код: {mechanic.Id}");
            builder.AddText($"Период: {start:dd.MM.yyyy} — {lastDay:dd.MM.yyyy} включительно. Заказов: {ordersCount}; расходов: {usagesCount}.");
            builder.AddText("Для заказа указан объём работ и запчасть по заказу; для расхода — списанное количество по каждой позиции. Пустая ячейка означает, что показатель не применяется.");
            if (rows.Count == 0) builder.AddText("За выбранный период операций нет.");
            builder.AddTable(["Дата и время", "Операция, №", "Вид работы", "Объём работ", "Запчасть (артикул)", "Расход, шт."],
                rows.Select(x => new object?[] { x.Date, $"{x.Kind} № {x.Id}", x.Work, x.Volume, x.Part, x.Quantity }),
                ["Итого", null, null, volume, null, quantity]);
            ReportFile.Write(path, tempPath => builder.Save(tempPath));
            logger.LogInformation("Excel сохранён: {Path}. Строк: {Rows}, заказов: {Orders}, расходов: {Usages}, объём работ: {Volume}, расход деталей: {Quantity}",
                path, rows.Count, ordersCount, usagesCount, volume, quantity);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ошибка отчёта Excel: механик {MechanicId}, период {From:d} — {To:d}, файл {Path}", mechanicId, from, to, path);
            throw;
        }
    }
}
