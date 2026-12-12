using System.Globalization;
using Microsoft.Extensions.Logging;
using ProjectAutoService.Entities.Enums;
using ProjectAutoService.Forms;
using ProjectAutoService.Repositories;

namespace ProjectAutoService.Reports;

public sealed class DirectoryWordReport(IMechanicRepository mechanicRepository,
    IServiceWorkRepository workRepository, ISparePartRepository partRepository, ILogger<DirectoryWordReport> logger)
{
    public void Generate(string path, bool mechanics, bool works, bool parts)
    {
        try
        {
            logger.LogInformation("Отчёт Word: механики={Mechanics}, виды работ={Works}, запчасти={Parts}, файл={Path}",
                mechanics, works, parts, path);
            if (!mechanics && !works && !parts)
                throw new ArgumentException("Выберите хотя бы один справочник.");

            var culture = CultureInfo.GetCultureInfo("ru-RU");
            var builder = new WordBuilder();
            builder.AddHeading("Справочники автосервиса", title: true);
            builder.AddText($"Дата формирования: {DateTime.Now.ToString("dd MMMM yyyy, HH:mm", culture)}");
            if (mechanics)
            {
                builder.AddHeading("Механики");
                var rows = mechanicRepository.ReadMechanics().OrderBy(x => x.FullName, StringComparer.Create(culture, true))
                    .ThenBy(x => x.Id).Select(x => new[] { x.Id.ToString(culture), x.FullName,
                        FormDisplay.QualificationName(x.MechanicQualification), x.Experience.ToString(culture) });
                builder.AddTable([900, 4200, 3000, 1500], rows.Prepend(["Код", "ФИО", "Квалификация", "Стаж, лет"]));
            }
            if (works)
            {
                builder.AddHeading("Виды работ");
                var rows = workRepository.ReadServiceWorks().OrderBy(x => x.WorkName, StringComparer.Create(culture, true))
                    .ThenBy(x => x.Id).Select(x => new[] { x.Id.ToString(culture), x.WorkName, Brands(x.CarBrand),
                        x.NormHours.ToString("0.##", culture), x.Price.ToString("N2", culture) });
                builder.AddTable([800, 3400, 2100, 1600, 1700], rows.Prepend(["Код", "Вид работ", "Марки авто", "Норма, ч", "Цена, руб."]));
            }
            if (parts)
            {
                builder.AddHeading("Запчасти");
                var rows = partRepository.ReadSpareParts().OrderBy(x => x.PartName, StringComparer.Create(culture, true))
                    .ThenBy(x => x.Id).Select(x => new[] { x.Id.ToString(culture), x.VendorCode,
                        x.PartName, x.StockCount.ToString(culture) });
                builder.AddTable([900, 2300, 4500, 1900], rows.Prepend(["Код", "Артикул", "Запчасть", "Остаток, шт."]));
            }
            ReportFile.Write(path, tempPath => builder.Save(tempPath));
            logger.LogInformation("Сформирован отчёт Word: {Path}", path);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Не удалось сформировать отчёт Word: {Path}", path);
            throw;
        }
    }

    private static string Brands(CarBrand flags)
    {
        if (flags == CarBrand.None) return "Не указаны";
        var names = Enum.GetValues<CarBrand>().Where(x => x != CarBrand.None && flags.HasFlag(x)).Select(x => x switch
        {
            CarBrand.Toyota => "Тойота",
            CarBrand.Ford => "Форд",
            CarBrand.BMW => "БМВ",
            CarBrand.Kia => "Киа",
            _ => x.ToString()
        });
        var result = string.Join(", ", names);
        return result.Length == 0 ? "Неизвестная марка" : result;
    }
}
