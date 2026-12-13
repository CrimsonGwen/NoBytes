using System.Globalization;

namespace Restaurant.Services
{
    public class ParameterMetadataHelper
    {
        public static (string Beschrijving, string Formaat, bool IsKern) GetMetadata(string? naam)
        {
            return (naam ?? string.Empty) switch
            {
                "RestaurantNaam" => ("Naam van het restaurant zoals weergegeven op de website en communicatie.", "Tekst (1–120 tekens)", true),
                "MaxReservatiesDagelijks" => ("Maximaal aantal reservaties per dag.", "Geheel getal (1–1000)", true),
                "OpeningstijdWeekdag" => ("Openingstijd op weekdagen.", "Tijd (HH:mm, bijv. 17:00)", true),
                "SluitingstijdWeekdag" => ("Sluitingstijd op weekdagen.", "Tijd (HH:mm, bijv. 23:00)", true),
                "OpeningstijdWeekend" => ("Openingstijd in het weekend.", "Tijd (HH:mm, bijv. 12:00)", true),
                "SluitingstijdWeekend" => ("Sluitingstijd in het weekend.", "Tijd (HH:mm, bijv. 24:00 of 00:00)", true),
                "MaxPersonenPerReservatie" => ("Maximaal aantal personen per afzonderlijke reservatie.", "Geheel getal (1–100)", true),
                "MinPersonenPerReservatie" => ("Minimaal aantal personen per afzonderlijke reservatie.", "Geheel getal (1–50)", true),
                "AnnulatieTermijn" => ("Minimale annuleringstermijn vóór de reservatie in uren.", "Geheel getal (0–720 uur)", true),
                "EmailVerzendingActief" => ("Schakelt automatische e-mailverzending globaal in of uit.", "0 of 1 (of true/false)", true),
                "BTWPercentage" => ("Standaard btw-percentage.", "Getal (0–100)", true),
                "ServiceKostPercentage" => ("Optioneel servicekostpercentage.", "Getal (0–100)", true),
                "MaxDagenVooruitReserveren" => ("Hoeveel dagen op voorhand gasten kunnen reserveren.", "Geheel getal (1–730 dagen)", true),
                "WelkomstmailVerzendDagen" => ("Aantal dagen na registratie/bevestiging voor de welkomstmail.", "Geheel getal (0–365 dagen)", true),
                "EvaluatiemailVerzendDagen" => ("Aantal dagen na bezoek waarop de evaluatiemail wordt verstuurd.", "Geheel getal (0–365 dagen)", true),
                "RestaurantTelefoon" => ("Telefoonnummer van het restaurant.", "Telefoonnummer (bijv. +32 9 123 45 67)", true),
                "RestaurantEmail" => ("Contact- en afzendadres voor e-mail.", "Geldig e-mailadres", true),
                "RestaurantAdres" => ("Fysiek adres van het restaurant.", "Tekst (3–250 tekens)", true),
                "KeukenSluitingstijd" => ("Tijdstip waarop de keuken sluit voor nieuwe bestellingen.", "Tijd (HH:mm, bijv. 22:00)", true),
                "ReservatieBevestigingVereist" => ("Geeft aan of handmatige bevestiging van een reservatie vereist is.", "0 of 1 (of true/false)", true),
                _ => ("Aangepaste systeemparameter.", "Tekst of getal (max. 500 tekens)", false)
            };
        }

        public static string? ValidateValue(string naam, string waarde)
        {
            var trimmed = waarde.Trim();

            switch (naam)
            {
                case "RestaurantNaam":
                    if (trimmed.Length < 2 || trimmed.Length > 120)
                        return "RestaurantNaam moet tussen 2 en 120 tekens lang zijn.";
                    return null;

                case "RestaurantAdres":
                    if (trimmed.Length < 3 || trimmed.Length > 250)
                        return "RestaurantAdres moet tussen 3 en 250 tekens lang zijn.";
                    return null;

                case "RestaurantEmail":
                    var emailAttr = new EmailAddressAttribute();
                    if (!emailAttr.IsValid(trimmed))
                        return "Voer een geldig e-mailadres in.";
                    return null;

                case "RestaurantTelefoon":
                    var cleanPhone = new string(trimmed.Where(c => char.IsDigit(c) || c == '+').ToArray());
                    if (cleanPhone.Length < 7 || cleanPhone.Length > 20)
                        return "Voer een geldig telefoonnummer in.";
                    return null;

                case "OpeningstijdWeekdag":
                case "SluitingstijdWeekdag":
                case "OpeningstijdWeekend":
                case "KeukenSluitingstijd":
                    if (!TimeOnly.TryParseExact(trimmed, new[] { "H:mm", "HH:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                        return "Gebruik een geldige tijdnotatie (HH:mm, bijv. 17:00).";
                    return null;

                case "SluitingstijdWeekend":
                    if (trimmed == "24:00")
                        return null;
                    if (!TimeOnly.TryParseExact(trimmed, new[] { "H:mm", "HH:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                        return "Gebruik HH:mm (bijv. 23:00, 00:00) of 24:00.";
                    return null;

                case "EmailVerzendingActief":
                case "ReservatieBevestigingVereist":
                    var lower = trimmed.ToLowerInvariant();
                    if (lower is not ("0" or "1" or "true" or "false"))
                        return "Gebruik 0 of 1 (of true/false) voor deze instelling.";
                    return null;

                case "BTWPercentage":
                case "ServiceKostPercentage":
                    if (!decimal.TryParse(trimmed.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var pct) || pct < 0 || pct > 100)
                        return "Percentage moet een getal zijn tussen 0 en 100.";
                    return null;

                case "MaxReservatiesDagelijks":
                    if (!int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxDag) || maxDag < 1 || maxDag > 1000)
                        return "MaxReservatiesDagelijks moet een geheel getal zijn tussen 1 en 1000.";
                    return null;

                case "MaxPersonenPerReservatie":
                    if (!int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxPers) || maxPers < 1 || maxPers > 100)
                        return "MaxPersonenPerReservatie moet een geheel getal zijn tussen 1 en 100.";
                    return null;

                case "MinPersonenPerReservatie":
                    if (!int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minPers) || minPers < 1 || minPers > 50)
                        return "MinPersonenPerReservatie moet een geheel getal zijn tussen 1 en 50.";
                    return null;

                case "AnnulatieTermijn":
                    if (!int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var uren) || uren < 0 || uren > 720)
                        return "AnnulatieTermijn moet een geheel getal zijn tussen 0 en 720 uur.";
                    return null;

                case "MaxDagenVooruitReserveren":
                    if (!int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var dagenVooruit) || dagenVooruit < 1 || dagenVooruit > 730)
                        return "MaxDagenVooruitReserveren moet een geheel getal zijn tussen 1 en 730 dagen.";
                    return null;

                case "WelkomstmailVerzendDagen":
                case "EvaluatiemailVerzendDagen":
                    if (!int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var mailDagen) || mailDagen < 0 || mailDagen > 365)
                        return "Aantal dagen moet een geheel getal zijn tussen 0 en 365.";
                    return null;

                default:
                    return null;
            }
        }
    }
}
