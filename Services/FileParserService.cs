using System.Globalization;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;

namespace InventoryAPI.Services
{
    public class FileParserService
    {
        public List<Dictionary<string, string>> Parse(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

            return ext switch
            {
                ".csv" => ParseCsv(file),
                ".xlsx" => ParseXlsx(file),
                _ => throw new InvalidOperationException($"Formato no soportado: {ext}. Use .csv o .xlsx.")
            };
        }

        private List<Dictionary<string, string>> ParseCsv(IFormFile file)
        {
            using var reader = new StreamReader(file.OpenReadStream());
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                MissingFieldFound = null,
                HeaderValidated = null,
                BadDataFound = null,
                TrimOptions = TrimOptions.Trim
            });

            csv.Read();
            csv.ReadHeader();
            var headers = csv.HeaderRecord ?? throw new InvalidOperationException("El archivo CSV no tiene encabezados.");

            var rows = new List<Dictionary<string, string>>();
            while (csv.Read())
            {
                var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var header in headers)
                {
                    row[header] = csv.GetField(header)?.Trim() ?? string.Empty;
                }
                rows.Add(row);
            }

            return rows;
        }

        private List<Dictionary<string, string>> ParseXlsx(IFormFile file)
        {
            using var stream = file.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheet(1);
            var rows = new List<Dictionary<string, string>>();

            var firstRow = worksheet.FirstRowUsed();
            if (firstRow == null)
                throw new InvalidOperationException("El archivo XLSX está vacío.");

            var headers = new List<string>();
            foreach (var cell in firstRow.Cells())
            {
                headers.Add(cell.GetString().Trim());
            }

            foreach (var row in worksheet.RowsUsed().Skip(1))
            {
                var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < headers.Count; i++)
                {
                    var cell = row.Cell(i + 1);
                    dict[headers[i]] = cell.Value.ToString().Trim();
                }
                rows.Add(dict);
            }

            return rows;
        }
    }
}
