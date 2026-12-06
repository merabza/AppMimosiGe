using System;
using AppMimosiGe.Application.Salary.Models;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.Salary.GetDeclarationFile;

//Month დეკლარაციის თვის ნებისმიერი დღეა. Xml: Excel 2003 XML ფაილი დეკლარაციაში ასატვირთად, არადა CSV
public sealed record GetDeclarationFileQuery(DateTime? Month, bool Xml = false) : IQuery<SalaryFile>;
