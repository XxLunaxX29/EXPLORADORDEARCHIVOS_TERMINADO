using EXPLORADORDEARCHIVOS_TERMINADO.Models;
using System.Globalization;

namespace EXPLORADORDEARCHIVOS_TERMINADO.Processing;

/// <summary>
/// Responsabilidad única: acceso dinámico a campos de un DataItem.
/// Abstrae si el campo es una propiedad conocida o vive en ExtraFields,
/// de modo que el resto del sistema no necesita hacer ese switch.
/// </summary>
public static class FieldAccessor
{
    public static string GetStringValue(DataItem item, string fieldName)
    {
        switch (fieldName.ToLowerInvariant())
        {
            case "company":   case "marca":       return item.Company;
            case "typename":                       return item.TypeName;
            case "cpu":                            return item.Cpu;
            case "title":     case "titulo":       return item.Title;
            case "genre":     case "genero":       return item.Genre;
            case "platform":  case "plataforma":   return item.Platform;
            case "tipo":      case "type":         return item.Tipo;
            case "modelo":    case "model":        return item.Modelo;
            case "username":  case "nombre":       return item.UserName;
            case "email":     case "correo":       return item.Email;
            case "region":    case "zona":         return item.Region;
            case "source":    case "fuente":       return item.Source.ToString();
        }

        return item.ExtraFields.TryGetValue(fieldName, out var extra) ? extra : string.Empty;
    }

    public static double GetNumericValue(DataItem item, string fieldName)
    {
        switch (fieldName.ToLowerInvariant())
        {
            case "id":                             return item.Id;
            case "price":     case "precio":       return item.Price;
            case "ram":                            return item.Ram;
            case "sales":     case "ventas":       return item.Sales;
            case "stock":     case "cantidad":     return item.Stock;
            case "minuto":    case "minute":       return item.Minuto;
            case "usocpu":                         return item.UsoCPU;
            case "temperatura": case "temperature": return item.Temperatura;
            case "fps":                            return item.FPS;
        }

        if (item.ExtraFields.TryGetValue(fieldName, out var extra) &&
            double.TryParse(extra, NumberStyles.Any, CultureInfo.InvariantCulture, out double val))
            return val;

        return 0;
    }

    /// <summary>
    /// Devuelve true si el campo existe en el item (aunque su valor sea cero).
    /// Útil para distinguir "campo no presente" de "campo con valor 0".
    /// </summary>
    public static bool TryGetNumericValue(DataItem item, string fieldName, out double value)
    {
        switch (fieldName.ToLowerInvariant())
        {
            case "id":            value = item.Id;          return true;
            case "price":
            case "precio":        value = item.Price;       return item.Price != 0 || item.Source == DataSource.CSV;
            case "ram":           value = item.Ram;         return item.Ram != 0;
            case "sales":
            case "ventas":        value = item.Sales;       return item.Sales != 0 || item.Source == DataSource.JSON;
            case "stock":
            case "cantidad":      value = item.Stock;       return item.Stock != 0 || item.Source == DataSource.XML;
            case "minuto":
            case "minute":        value = item.Minuto;      return item.Minuto != 0;
            case "usocpu":        value = item.UsoCPU;      return item.UsoCPU != 0;
            case "temperatura":
            case "temperature":   value = item.Temperatura; return item.Temperatura != 0;
            case "fps":           value = item.FPS;         return item.FPS != 0;
        }

        if (item.ExtraFields.TryGetValue(fieldName, out var extra) &&
            double.TryParse(extra, NumberStyles.Any, CultureInfo.InvariantCulture, out value))
            return true;

        value = 0;
        return false;
    }

    /// <summary>
    /// Analiza los items y descubre qué campos de texto y numéricos contienen datos reales.
    /// Incluye propiedades conocidas y ExtraFields.
    /// </summary>
    public static (List<string> StringFields, List<string> NumericFields)
        DiscoverFields(List<DataItem> items)
    {
        var stringFields = new List<string>();
        var numericFields = new List<string>();
        var strSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var numSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in items)
        {
            if (!string.IsNullOrEmpty(item.Company)  && strSet.Add("Company"))  stringFields.Add("Company");
            if (!string.IsNullOrEmpty(item.TypeName) && strSet.Add("TypeName")) stringFields.Add("TypeName");
            if (!string.IsNullOrEmpty(item.Cpu)      && strSet.Add("Cpu"))      stringFields.Add("Cpu");
            if (!string.IsNullOrEmpty(item.Title)    && strSet.Add("Title"))    stringFields.Add("Title");
            if (!string.IsNullOrEmpty(item.Genre)    && strSet.Add("Genre"))    stringFields.Add("Genre");
            if (!string.IsNullOrEmpty(item.Platform) && strSet.Add("Platform")) stringFields.Add("Platform");
            if (!string.IsNullOrEmpty(item.Tipo)     && strSet.Add("Tipo"))     stringFields.Add("Tipo");
            if (!string.IsNullOrEmpty(item.Modelo)   && strSet.Add("Modelo"))   stringFields.Add("Modelo");
            if (!string.IsNullOrEmpty(item.UserName) && strSet.Add("UserName")) stringFields.Add("UserName");
            if (!string.IsNullOrEmpty(item.Email)    && strSet.Add("Email"))    stringFields.Add("Email");
            if (!string.IsNullOrEmpty(item.Region)   && strSet.Add("Region"))   stringFields.Add("Region");

            if (item.Price      > 0 && numSet.Add("Price"))       numericFields.Add("Price");
            if (item.Ram        > 0 && numSet.Add("Ram"))         numericFields.Add("Ram");
            if (item.Sales      > 0 && numSet.Add("Sales"))       numericFields.Add("Sales");
            if (item.Stock      > 0 && numSet.Add("Stock"))       numericFields.Add("Stock");
            if (item.Minuto     > 0 && numSet.Add("Minuto"))      numericFields.Add("Minuto");
            if (item.UsoCPU     > 0 && numSet.Add("UsoCPU"))      numericFields.Add("UsoCPU");
            if (item.Temperatura> 0 && numSet.Add("Temperatura")) numericFields.Add("Temperatura");
            if (item.FPS        > 0 && numSet.Add("FPS"))         numericFields.Add("FPS");

            foreach (var kv in item.ExtraFields)
            {
                if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                if (double.TryParse(kv.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
                { if (numSet.Add(kv.Key)) numericFields.Add(kv.Key); }
                else
                { if (strSet.Add(kv.Key)) stringFields.Add(kv.Key); }
            }
        }

        return (stringFields, numericFields);
    }
}
