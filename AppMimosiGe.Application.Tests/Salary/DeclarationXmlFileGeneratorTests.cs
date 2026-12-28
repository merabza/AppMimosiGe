using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using AppMimosiGe.Application.Salary.Models;
using Xunit;

namespace AppMimosiGe.Application.Tests.Salary;

public sealed class DeclarationXmlFileGeneratorTests
{
    private static readonly XNamespace Ss = "urn:schemas-microsoft-com:office:spreadsheet";

    private static DeclarationFileRow Declaration(int saId, string personalId = "1001012345",
        string? legalAddress = "თბილისი, ვაკე", int? rsQuoteTypeId = 1, decimal gross = 4772.5m,
        string? legalName = null, decimal taxFree = 0m)
    {
        return new DeclarationFileRow(saId, personalId, legalName, "ანა", "ბერიძე", legalAddress, "268", rsQuoteTypeId,
            gross, new DateTime(2026, 10, 5, 0, 0, 0, DateTimeKind.Unspecified), taxFree);
    }

    [Fact]
    public void File_WritesTheTaxFreeAmountAsOtherBenefits()
    {
        XElement row = Table(DeclarationXmlFileGenerator.File([Declaration(1, taxFree: 1100.5m)])).Elements(Ss + "Row")
            .Last();

        Assert.Equal("1100.5", row.Elements(Ss + "Cell").ElementAt(8).Value);
    }

    private static XElement Table(byte[] content)
    {
        using var stream = new MemoryStream(content);
        XDocument document = XDocument.Load(stream);
        XElement worksheet = Assert.Single(document.Root!.Elements(Ss + "Worksheet"));
        Assert.Equal("data", (string?)worksheet.Attribute(Ss + "Name"));
        return worksheet.Element(Ss + "Table")!;
    }

    private static List<string[]> Rows(XElement table)
    {
        return table.Elements(Ss + "Row").Select(row => row.Elements(Ss + "Cell").Select(cell =>
        {
            XElement data = cell.Element(Ss + "Data")!;
            Assert.Equal("String", (string?)data.Attribute(Ss + "Type"));
            return data.Value;
        }).ToArray()).ToList();
    }

    [Fact]
    public void File_IsTheRsGeSampleFormatWithTheCsvValues()
    {
        // Act
        XElement table = Table(DeclarationXmlFileGenerator.File([Declaration(1)]));

        // Assert
        List<string[]> rows = Rows(table);
        Assert.Equal(2, rows.Count);
        Assert.Equal(DeclarationXmlFileGenerator.Headers, rows[0]);
        Assert.Equal([
            "01001012345", "ანა", "ბერიძე", "თბილისი, ვაკე", "268", "4", "1", "4772.5", "0", "05.10.2026", "20", "0",
            "0"
        ], rows[1]);
        Assert.Equal("13", (string?)table.Attribute(Ss + "ExpandedColumnCount"));
        Assert.Equal("2", (string?)table.Attribute(Ss + "ExpandedRowCount"));
        Assert.Equal("s63",
            (string?)table.Elements(Ss + "Row").First().Elements(Ss + "Cell").First().Attribute(Ss + "StyleID"));
    }

    [Fact]
    public void File_RowsAreOrderedByLineAndEmptyValuesAreEmptyCells()
    {
        // Act
        XElement table = Table(DeclarationXmlFileGenerator.File([
            Declaration(2, legalAddress: null, rsQuoteTypeId: null, gross: 1250m, legalName: "შპს \"ა&ბ\" <x>"),
            Declaration(1, gross: 0.1m)
        ]));

        // Assert
        List<string[]> rows = Rows(table);
        Assert.Equal(3, rows.Count);
        Assert.Equal("0.1", rows[1][7]);
        Assert.Equal(["შპს \"ა&ბ\" <x>", "ბერიძე", string.Empty, "268", "4", string.Empty, "1250"], rows[2][1..8]);
        Assert.Equal("3", (string?)table.Attribute(Ss + "ExpandedRowCount"));
    }

    [Fact]
    public void File_IsUtf8WithoutBomAndCrLf()
    {
        // Act
        byte[] content = DeclarationXmlFileGenerator.File([]);

        // Assert
        string text = Encoding.UTF8.GetString(content);
        Assert.StartsWith("<?xml version=\"1.0\"?>\r\n<?mso-application progid=\"Excel.Sheet\"?>\r\n", text,
            StringComparison.Ordinal);
        Assert.EndsWith(" </Worksheet>\r\n</Workbook>\r\n", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", text.Replace("\r\n", string.Empty, StringComparison.Ordinal),
            StringComparison.Ordinal);
        Assert.Single(Rows(Table(content)));
    }

    [Fact]
    public void Headers_AreTheThirteenColumnsOfTheCsvFile()
    {
        Assert.Equal(SalaryFilesGenerator.DeclarationFileHeader.Trim('"').Split("\",\""),
            DeclarationXmlFileGenerator.Headers.Select(x => x.TrimEnd()));
    }

    [Theory]
    [InlineData(2026, 10, "TaxDepDeclaration_2026_10.xml")]
    [InlineData(2027, 3, "TaxDepDeclaration_2027_3.xml")]
    public void FileName_HasNoLeadingZeros(int year, int month, string expected)
    {
        Assert.Equal(expected,
            DeclarationXmlFileGenerator.FileName(new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Unspecified)));
    }

    [Theory]
    [InlineData("a&b<c>d\"e", "a&amp;b&lt;c&gt;d\"e")]
    [InlineData("ანა", "ანა")]
    public void EscapeXml_EscapesAmpersandAndAngleBrackets(string value, string expected)
    {
        Assert.Equal(expected, DeclarationXmlFileGenerator.EscapeXml(value));
    }
}
