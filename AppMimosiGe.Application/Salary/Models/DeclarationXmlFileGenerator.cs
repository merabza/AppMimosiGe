using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     შემოსავლების სამსახურის დეკლარაციაში ასატვირთი ფაილი Excel 2003 XML (SpreadsheetML) ფორმატით, rs.ge-ს ნიმუშის
///     (temp_30_3017_3.xml) მიხედვით: ფურცელი "data", სათაურის სტრიქონი და უწყისის სტრიქონები, ყველა უჯრა ტექსტია.
///     მნიშვნელობები CSV ფაილისაა (SalaryFilesGenerator.DeclarationFile). UTF-8 BOM-ის გარეშე, CRLF-ით, როგორც ნიმუში
/// </summary>
public static class DeclarationXmlFileGenerator
{
    private const string NewLine = "\r\n";

    private const string Head = """
                                <?xml version="1.0"?>
                                <?mso-application progid="Excel.Sheet"?>
                                <Workbook xmlns="urn:schemas-microsoft-com:office:spreadsheet"
                                 xmlns:o="urn:schemas-microsoft-com:office:office"
                                 xmlns:x="urn:schemas-microsoft-com:office:excel"
                                 xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet"
                                 xmlns:html="http://www.w3.org/TR/REC-html40" xmlns:user="urn:my-scripts">
                                 <ExcelWorkbook xmlns="urn:schemas-microsoft-com:office:excel">
                                  <ProtectStructure>False</ProtectStructure>
                                  <ProtectWindows>False</ProtectWindows>
                                 </ExcelWorkbook>
                                 <Styles>
                                  <Style ss:ID="Default" ss:Name="Normal">
                                   <Alignment ss:Vertical="Bottom"/>
                                   <Borders/>
                                   <Font ss:FontName="Calibri" x:Family="Swiss" ss:Size="11" ss:Color="#000000"/>
                                   <Interior/>
                                   <NumberFormat/>
                                   <Protection/>
                                  </Style>
                                  <Style ss:ID="s62">
                                   <NumberFormat ss:Format="@"/>
                                  </Style>
                                  <Style ss:ID="s63">
                                   <Alignment ss:Horizontal="Center" ss:Vertical="Center" ss:WrapText="1"/>
                                   <Borders>
                                    <Border ss:Position="Bottom" ss:LineStyle="Continuous" ss:Weight="1"/>
                                    <Border ss:Position="Left" ss:LineStyle="Continuous" ss:Weight="1"/>
                                    <Border ss:Position="Right" ss:LineStyle="Continuous" ss:Weight="1"/>
                                    <Border ss:Position="Top" ss:LineStyle="Continuous" ss:Weight="1"/>
                                   </Borders>
                                   <Interior ss:Color="#EEECE1" ss:Pattern="Solid"/>
                                  </Style>
                                 </Styles>
                                 <Worksheet ss:Name="data">
                                """;

    private const string Columns = """
                                      <Column ss:StyleID="s62" ss:AutoFitWidth="0" ss:Width="103.5"/>
                                      <Column ss:StyleID="s62" ss:AutoFitWidth="0" ss:Width="110.25"/>
                                      <Column ss:StyleID="s62" ss:AutoFitWidth="0" ss:Width="98.25"/>
                                      <Column ss:StyleID="s62" ss:Width="80.25"/>
                                      <Column ss:StyleID="s62" ss:AutoFitWidth="0" ss:Width="110.25"/>
                                      <Column ss:StyleID="s62" ss:Width="80.25"/>
                                      <Column ss:StyleID="s62" ss:AutoFitWidth="0" ss:Width="76.5"/>
                                      <Column ss:StyleID="s62" ss:Width="80.25" ss:Span="1"/>
                                      <Column ss:Index="10" ss:StyleID="s62" ss:AutoFitWidth="0" ss:Width="108"/>
                                      <Column ss:StyleID="s62" ss:AutoFitWidth="0" ss:Width="102"/>
                                      <Column ss:StyleID="s62" ss:AutoFitWidth="0" ss:Width="103.5"/>
                                      <Column ss:StyleID="s62" ss:AutoFitWidth="0" ss:Width="117.75"/>
                                   """;

    private const string Tail = """
                                  </Table>
                                  <WorksheetOptions xmlns="urn:schemas-microsoft-com:office:excel">
                                   <PageSetup>
                                    <Header x:Margin="0.3"/>
                                    <Footer x:Margin="0.3"/>
                                    <PageMargins x:Bottom="0.75" x:Left="0.7" x:Right="0.7" x:Top="0.75"/>
                                   </PageSetup>
                                   <Selected/>
                                   <ProtectObjects>False</ProtectObjects>
                                   <ProtectScenarios>False</ProtectScenarios>
                                  </WorksheetOptions>
                                 </Worksheet>
                                </Workbook>
                                """;

    //ნიმუშის სათაურები, ზოგის ბოლოს ჰარით
    public static readonly IReadOnlyList<string> Headers =
    [
        "საიდენტიფიკაციო ნომერი (პირადი ნომერი) ", "თანხის მიმღების სახელი/სამართლებრივი ფორმა",
        "თანხის მიმღების გვარი/დასახელება", "მისამართი ", "პირის რეზიდენტობა (ქვეყანა) ",
        "შემოსავლის მიმღებ პირთა კატეგორია", "განაცემის სახე", "განაცემი თანხა (ლარი) ", "სხვა შეღავათები",
        "გაცემის თარიღი", "წყაროსთან დასაკავებელი გადასახადის განაკვეთი",
        "საერთაშორისო ხელშეკრულების საფუძველზე გათავისუფლებას ან შემცირებას დაქვემდებარებული გადასახადის თანხა",
        "ორმაგი დაბეგვრის თავიდან აცილების შესახებ ხელშეკრულების საფუძველზე ჩათვლას დაქვემდებარებული, უცხო ქვეყანაში გადახდილი გადასახადის თანხა"
    ];

    public static string FileName(DateTime month)
    {
        return string.Create(CultureInfo.InvariantCulture, $"TaxDepDeclaration_{month.Year}_{month.Month}.xml");
    }

    //სტრიქონების რიგი და მნიშვნელობები CSV ფაილისაა; ცარიელი მისამართი და განაცემის სახე ცარიელ უჯრად იწერება
    public static byte[] File(IEnumerable<DeclarationFileRow> rows)
    {
        List<string[]> lines = rows.OrderBy(x => x.SaId).Select(Values).ToList();

        var text = new StringBuilder(Head.ReplaceLineEndings(NewLine)).Append(NewLine)
            .Append("  <Table ss:ExpandedColumnCount=\"").Append(Headers.Count.ToString(CultureInfo.InvariantCulture))
            .Append("\" ss:ExpandedRowCount=\"").Append((lines.Count + 1).ToString(CultureInfo.InvariantCulture))
            .Append("\" x:FullColumns=\"1\"").Append(NewLine)
            .Append("   x:FullRows=\"1\" ss:StyleID=\"s62\" ss:DefaultRowHeight=\"15\">").Append(NewLine)
            .Append(Columns.ReplaceLineEndings(NewLine)).Append(NewLine);

        AppendRow(text, "   <Row ss:AutoFitHeight=\"0\" ss:Height=\"160.5\">", " ss:StyleID=\"s63\"", Headers);
        foreach (string[] line in lines)
        {
            AppendRow(text, "   <Row ss:AutoFitHeight=\"0\">", string.Empty, line);
        }

        text.Append(Tail.ReplaceLineEndings(NewLine)).Append(NewLine);
        return Encoding.UTF8.GetBytes(text.ToString());
    }

    //XML-ის ტექსტისთვის აკრძალული სიმბოლოები
    public static string EscapeXml(string value)
    {
        return value.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);
    }

    private static string[] Values(DeclarationFileRow row)
    {
        return
        [
            SalaryFilesGenerator.FormatPersonalId(row.PersonalId), row.LegalName ?? row.FirstName, row.LastName,
            row.LegalAddress ?? string.Empty, row.CountryCode, "4",
            row.RsQuoteTypeId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            SalaryFilesGenerator.VbaNumber(row.AmountGross),
            SalaryFilesGenerator.VbaNumber(row.TaxFreeAmount),
            row.TransferDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture), "20", "0", "0"
        ];
    }

    private static void AppendRow(StringBuilder text, string rowStart, string cellAttributes,
        IEnumerable<string> values)
    {
        text.Append(rowStart).Append(NewLine);
        foreach (string value in values)
        {
            text.Append("    <Cell").Append(cellAttributes).Append("><Data ss:Type=\"String\">")
                .Append(EscapeXml(value)).Append("</Data></Cell>").Append(NewLine);
        }

        text.Append("   </Row>").Append(NewLine);
    }
}
