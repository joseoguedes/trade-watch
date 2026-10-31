using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Tradewatch
{
    // The exchange list and the bundled holiday data, shared by the Windows and Android apps.
    public static class ExchangeData
    {
        // Exchange time zones are Windows ids ("Eastern Standard Time"). Windows finds them directly;
        // Android needs the matching IANA id ("America/New_York").
        public static TimeZoneInfo FindTimeZone(string id)
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) when (TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out var iana))
            {
                return TimeZoneInfo.FindSystemTimeZoneById(iana);
            }
        }

        // Loads holidays.json (built into this library) into per-exchange lookups.
        public static bool ReadEmbeddedHolidays(Dictionary<string, Dictionary<string, string>> holidays,
                                                Dictionary<string, Dictionary<string, TimeSpan>> earlyCloses)
        {
            using var stream = typeof(ExchangeData).Assembly.GetManifestResourceStream("holidays.json");
            if (stream == null) return false;
            var json = new StreamReader(stream).ReadToEnd();
            var raw = JsonSerializer.Deserialize<Dictionary<string, ExchangeCalendar>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (raw == null) return false;
            foreach (var (name, cal) in raw)
            {
                holidays[name] = cal.Holidays;
                earlyCloses[name] = cal.EarlyCloses
                    .Where(kv => TimeSpan.TryParse(kv.Value, out _))
                    .ToDictionary(kv => kv.Key, kv => TimeSpan.Parse(kv.Value));
            }
            return true;
        }

        public static List<Exchange> GetExchanges() => new List<Exchange>
        {
            // ── North America ──────────────────────────────────────────────────────
            new Exchange { Name = "New York Stock Exchange (NYSE)", TimeZone = "Eastern Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(16,0,0), PreMarketOpen = new TimeSpan(4,0,0), PreMarketClose = new TimeSpan(9,30,0), AfterHoursOpen = new TimeSpan(16,0,0), AfterHoursClose = new TimeSpan(20,0,0), Region = "North America" },
            new Exchange { Name = "NASDAQ", TimeZone = "Eastern Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(16,0,0), PreMarketOpen = new TimeSpan(4,0,0), PreMarketClose = new TimeSpan(9,30,0), AfterHoursOpen = new TimeSpan(16,0,0), AfterHoursClose = new TimeSpan(20,0,0), Region = "North America" },
            new Exchange { Name = "Toronto Stock Exchange (TSX)", TimeZone = "Eastern Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(16,0,0), Region = "North America" },
            new Exchange { Name = "Bolsa Mexicana de Valores (BMV)", TimeZone = "Central Standard Time (Mexico)", Open = new TimeSpan(8,30,0), Close = new TimeSpan(15,0,0), Region = "North America" },
            new Exchange { Name = "Bermuda Stock Exchange (BSX)", TimeZone = "Atlantic Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(16,30,0), Region = "North America" },

            // ── Latin America ──────────────────────────────────────────────────────
            new Exchange { Name = "São Paulo Stock Exchange (B3)", TimeZone = "E. South America Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(17,0,0), Region = "Latin America" },
            new Exchange { Name = "Buenos Aires Stock Exchange (BCBA)", TimeZone = "Argentina Standard Time", Open = new TimeSpan(11,0,0), Close = new TimeSpan(17,0,0), Region = "Latin America" },
            new Exchange { Name = "Santiago Stock Exchange (BCS)", TimeZone = "Pacific SA Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(17,0,0), Region = "Latin America" },
            new Exchange { Name = "Bolsa de Valores de Colombia (BVC)", TimeZone = "SA Pacific Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(16,0,0), Region = "Latin America" },
            new Exchange { Name = "Bolsa de Valores de Lima (BVL)", TimeZone = "SA Pacific Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(16,0,0), Region = "Latin America" },
            new Exchange { Name = "Jamaica Stock Exchange (JSE)", TimeZone = "SA Pacific Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(14,0,0), Region = "Latin America" },
            new Exchange { Name = "Trinidad and Tobago Stock Exchange (TTSE)", TimeZone = "SA Western Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(14,0,0), Region = "Latin America" },
            new Exchange { Name = "Barbados Stock Exchange (BDE)", TimeZone = "SA Western Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(13,0,0), Region = "Latin America" },
            new Exchange { Name = "Panama Stock Exchange (BVPSI)", TimeZone = "SA Pacific Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(15,0,0), Region = "Latin America" },

            // ── Western Europe ─────────────────────────────────────────────────────
            new Exchange { Name = "London Stock Exchange (LSE)", TimeZone = "GMT Standard Time", Open = new TimeSpan(8,0,0), Close = new TimeSpan(16,30,0), Region = "Europe" },
            new Exchange { Name = "Euronext Paris", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,30,0), Region = "Europe" },
            new Exchange { Name = "Deutsche Börse (Frankfurt)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,30,0), Region = "Europe" },
            new Exchange { Name = "SIX Swiss Exchange (Zurich)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,30,0), Region = "Europe" },
            new Exchange { Name = "Madrid Stock Exchange (Bolsa de Madrid)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,30,0), Region = "Europe" },
            new Exchange { Name = "Borsa Italiana (Milan)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,30,0), Region = "Europe" },
            new Exchange { Name = "Euronext Amsterdam", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,30,0), Region = "Europe" },
            new Exchange { Name = "Euronext Brussels", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,30,0), Region = "Europe" },
            new Exchange { Name = "Euronext Dublin (ISEQ)", TimeZone = "GMT Standard Time", Open = new TimeSpan(8,0,0), Close = new TimeSpan(16,30,0), Region = "Europe" },
            new Exchange { Name = "Euronext Lisbon (PSI)", TimeZone = "GMT Standard Time", Open = new TimeSpan(8,0,0), Close = new TimeSpan(16,30,0), Region = "Europe" },
            new Exchange { Name = "Vienna Stock Exchange (WBAG)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,30,0), Region = "Europe" },
            new Exchange { Name = "Oslo Stock Exchange (OSE)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(16,25,0), Region = "Europe" },
            new Exchange { Name = "Stockholm Stock Exchange (OMX)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,30,0), Region = "Europe" },
            new Exchange { Name = "Luxembourg Stock Exchange (LuxSE)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,40,0), Region = "Europe" },
            new Exchange { Name = "Malta Stock Exchange", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(15,30,0), Region = "Europe" },
            new Exchange { Name = "Nasdaq Iceland", TimeZone = "Greenwich Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(15,30,0), Region = "Europe" },

            // ── Northern Europe ────────────────────────────────────────────────────
            new Exchange { Name = "Helsinki Stock Exchange (NASDAQ OMX)", TimeZone = "FLE Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(18,30,0), Region = "Europe" },
            new Exchange { Name = "Nasdaq Tallinn", TimeZone = "FLE Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(16,0,0), Region = "Europe" },
            new Exchange { Name = "Nasdaq Riga", TimeZone = "FLE Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(16,0,0), Region = "Europe" },
            new Exchange { Name = "Nasdaq Vilnius", TimeZone = "FLE Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(16,0,0), Region = "Europe" },

            // ── Eastern / Southern Europe ──────────────────────────────────────────
            new Exchange { Name = "Athens Stock Exchange (ATHEX)", TimeZone = "GTB Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(17,20,0), Region = "Europe" },
            new Exchange { Name = "Warsaw Stock Exchange (GPW)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,5,0), Region = "Europe" },
            new Exchange { Name = "Prague Stock Exchange (PSE)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(16,20,0), Region = "Europe" },
            new Exchange { Name = "Budapest Stock Exchange (BSE)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,0,0), Region = "Europe" },
            new Exchange { Name = "Bucharest Stock Exchange (BVB)", TimeZone = "GTB Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(17,45,0), Region = "Europe" },
            new Exchange { Name = "Zagreb Stock Exchange (ZSE)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(16,0,0), Region = "Europe" },
            new Exchange { Name = "Sofia Stock Exchange", TimeZone = "GTB Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(17,30,0), Region = "Europe" },
            new Exchange { Name = "Cyprus Stock Exchange (CSE)", TimeZone = "GTB Standard Time", Open = new TimeSpan(10,30,0), Close = new TimeSpan(17,0,0), Region = "Europe" },
            new Exchange { Name = "Borsa Istanbul (BIST)", TimeZone = "Turkey Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(18,0,0), Region = "Europe" },
            new Exchange { Name = "Moscow Exchange (MOEX)", TimeZone = "Russian Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(18,50,0), Region = "Europe" },
            new Exchange { Name = "Nasdaq Copenhagen (XCSE)", TimeZone = "W. Europe Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,0,0), Region = "Europe" },
            new Exchange { Name = "Belgrade Stock Exchange (BELEX)", TimeZone = "Central Europe Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(14,0,0), Region = "Europe" },
            new Exchange { Name = "Ljubljana Stock Exchange (LJSE)", TimeZone = "Central Europe Standard Time", Open = new TimeSpan(9,15,0), Close = new TimeSpan(15,15,0), Region = "Europe" },

            // ── Middle East — Sun–Thu ──────────────────────────────────────────────
            new Exchange { Name = "Saudi Stock Exchange (Tadawul)", TimeZone = "Arab Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(15,0,0), WeekendDays = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday }, Region = "Middle East" },
            new Exchange { Name = "Qatar Stock Exchange (QSE)", TimeZone = "Arab Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(13,15,0), WeekendDays = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday }, Region = "Middle East" },
            new Exchange { Name = "Kuwait Boursa", TimeZone = "Arab Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(13,0,0), WeekendDays = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday }, Region = "Middle East" },
            new Exchange { Name = "Bahrain Bourse (BHB)", TimeZone = "Arab Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(13,0,0), WeekendDays = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday }, Region = "Middle East" },
            new Exchange { Name = "Muscat Securities Market (MSM)", TimeZone = "Arabian Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(13,0,0), WeekendDays = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday }, Region = "Middle East" },
            new Exchange { Name = "Egyptian Exchange (EGX)", TimeZone = "Egypt Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(14,30,0), WeekendDays = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday }, Region = "Middle East" },
            new Exchange { Name = "Amman Stock Exchange (ASE)", TimeZone = "Jordan Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(14,0,0), WeekendDays = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday }, Region = "Middle East" },
            new Exchange { Name = "Palestine Exchange (PEX)", TimeZone = "Israel Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(13,0,0), WeekendDays = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday }, Region = "Middle East" },
            new Exchange { Name = "Iraq Stock Exchange (ISX)", TimeZone = "Arab Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(13,0,0), WeekendDays = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday }, Region = "Middle East" },

            // ── Middle East — Mon–Fri (UAE changed work week Jan 2022) ─────────────
            new Exchange { Name = "Tel Aviv Stock Exchange (TASE)", TimeZone = "Israel Standard Time", Open = new TimeSpan(9,59,0), Close = new TimeSpan(17,15,0), FridayClose = new TimeSpan(13,50,0), Region = "Middle East" },
            new Exchange { Name = "Dubai Financial Market (DFM)", TimeZone = "Arabian Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(14,50,0), Region = "Middle East" },
            new Exchange { Name = "Abu Dhabi Securities Exchange (ADX)", TimeZone = "Arabian Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(14,30,0), Region = "Middle East" },
            new Exchange { Name = "Beirut Stock Exchange (BSE)", TimeZone = "Middle East Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(12,30,0), Region = "Middle East" },

            // ── North Africa ───────────────────────────────────────────────────────
            new Exchange { Name = "Casablanca Stock Exchange", TimeZone = "Morocco Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(15,30,0), Region = "Africa" },
            new Exchange { Name = "Tunis Stock Exchange (BVMT)", TimeZone = "W. Central Africa Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(13,30,0), Region = "Africa" },

            // ── Sub-Saharan Africa ─────────────────────────────────────────────────
            new Exchange { Name = "Johannesburg Stock Exchange (JSE)", TimeZone = "South Africa Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,0,0), Region = "Africa" },
            new Exchange { Name = "Nigeria Exchange Group (NGX)", TimeZone = "W. Central Africa Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(14,30,0), Region = "Africa" },
            new Exchange { Name = "Nairobi Securities Exchange (NSE)", TimeZone = "E. Africa Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(15,0,0), Region = "Africa" },
            new Exchange { Name = "Ghana Stock Exchange (GSE)", TimeZone = "Greenwich Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(15,0,0), Region = "Africa" },
            new Exchange { Name = "BRVM (West Africa)", TimeZone = "Greenwich Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(15,0,0), Region = "Africa" },
            new Exchange { Name = "Stock Exchange of Mauritius (SEM)", TimeZone = "Mauritius Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(13,30,0), Region = "Africa" },
            new Exchange { Name = "Botswana Stock Exchange (BSE)", TimeZone = "South Africa Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(13,0,0), Region = "Africa" },
            new Exchange { Name = "Zimbabwe Stock Exchange (ZSE)", TimeZone = "South Africa Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(16,0,0), Region = "Africa" },
            new Exchange { Name = "Dar es Salaam Stock Exchange (DSE)", TimeZone = "E. Africa Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(14,0,0), Region = "Africa" },
            new Exchange { Name = "Lusaka Securities Exchange (LuSE)", TimeZone = "South Africa Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(14,0,0), Region = "Africa" },
            new Exchange { Name = "Uganda Securities Exchange (USE)", TimeZone = "E. Africa Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(15,0,0), Region = "Africa" },
            new Exchange { Name = "Rwanda Stock Exchange (RSE)", TimeZone = "South Africa Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(12,0,0), Region = "Africa" },
            new Exchange { Name = "Namibia Stock Exchange (NSX)", TimeZone = "South Africa Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,0,0), Region = "Africa" },

            // ── South Asia ─────────────────────────────────────────────────────────
            new Exchange { Name = "Bombay Stock Exchange (BSE)", TimeZone = "India Standard Time", Open = new TimeSpan(9,15,0), Close = new TimeSpan(15,30,0), Region = "Asia" },
            new Exchange { Name = "National Stock Exchange of India (NSE)", TimeZone = "India Standard Time", Open = new TimeSpan(9,15,0), Close = new TimeSpan(15,30,0), Region = "Asia" },
            new Exchange { Name = "Pakistan Stock Exchange (PSX)", TimeZone = "Pakistan Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(15,30,0), Region = "Asia" },
            new Exchange { Name = "Colombo Stock Exchange (CSE)", TimeZone = "India Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(14,30,0), Region = "Asia" },
            new Exchange { Name = "Dhaka Stock Exchange (DSE)", TimeZone = "Bangladesh Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(14,30,0), WeekendDays = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday }, Region = "Asia" },
            new Exchange { Name = "Nepal Stock Exchange (NEPSE)", TimeZone = "Nepal Standard Time", Open = new TimeSpan(11,0,0), Close = new TimeSpan(15,0,0), WeekendDays = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday }, Region = "Asia" },

            // ── East Asia ──────────────────────────────────────────────────────────
            new Exchange { Name = "Shanghai Stock Exchange (SSE)", TimeZone = "China Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(15,0,0), LunchStart = new TimeSpan(11,30,0), LunchEnd = new TimeSpan(13,0,0), Region = "Asia" },
            new Exchange { Name = "Shenzhen Stock Exchange (SZSE)", TimeZone = "China Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(15,0,0), LunchStart = new TimeSpan(11,30,0), LunchEnd = new TimeSpan(13,0,0), Region = "Asia" },
            new Exchange { Name = "Hong Kong Stock Exchange (HKEX)", TimeZone = "China Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(16,0,0), LunchStart = new TimeSpan(12,0,0), LunchEnd = new TimeSpan(13,0,0), Region = "Asia" },
            new Exchange { Name = "Tokyo Stock Exchange (TSE)", TimeZone = "Tokyo Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(15,30,0), Region = "Asia" },
            new Exchange { Name = "Korea Exchange (KRX)", TimeZone = "Korea Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(15,30,0), Region = "Asia" },
            new Exchange { Name = "Taiwan Stock Exchange (TWSE)", TimeZone = "Taipei Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(13,30,0), Region = "Asia" },
            new Exchange { Name = "Mongolia Stock Exchange (MSE)", TimeZone = "Ulaanbaatar Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(13,0,0), Region = "Asia" },
            new Exchange { Name = "Kazakhstan Stock Exchange (KASE)", TimeZone = "Ekaterinburg Standard Time", Open = new TimeSpan(11,0,0), Close = new TimeSpan(17,0,0), Region = "Asia" },
            new Exchange { Name = "Beijing Stock Exchange (BSE)", TimeZone = "China Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(15,0,0), LunchStart = new TimeSpan(11,30,0), LunchEnd = new TimeSpan(13,0,0), Region = "Asia" },
            new Exchange { Name = "Baku Stock Exchange (BSEX)", TimeZone = "Azerbaijan Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(17,0,0), Region = "Asia" },
            new Exchange { Name = "Tashkent Stock Exchange (UZSE)", TimeZone = "West Asia Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(18,0,0), LunchStart = new TimeSpan(13,0,0), LunchEnd = new TimeSpan(14,0,0), Region = "Asia" },

            // ── Southeast Asia ─────────────────────────────────────────────────────
            new Exchange { Name = "Singapore Exchange (SGX)", TimeZone = "Singapore Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,0,0), Region = "Asia" },
            new Exchange { Name = "Bursa Malaysia (KLSE)", TimeZone = "Singapore Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(17,0,0), LunchStart = new TimeSpan(12,30,0), LunchEnd = new TimeSpan(14,30,0), Region = "Asia" },
            new Exchange { Name = "Philippine Stock Exchange (PSE)", TimeZone = "Singapore Standard Time", Open = new TimeSpan(9,30,0), Close = new TimeSpan(15,30,0), Region = "Asia" },
            new Exchange { Name = "Stock Exchange of Thailand (SET)", TimeZone = "SE Asia Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(16,30,0), LunchStart = new TimeSpan(12,30,0), LunchEnd = new TimeSpan(14,30,0), Region = "Asia" },
            new Exchange { Name = "Ho Chi Minh Stock Exchange (HOSE)", TimeZone = "SE Asia Standard Time", Open = new TimeSpan(9,15,0), Close = new TimeSpan(14,30,0), LunchStart = new TimeSpan(11,30,0), LunchEnd = new TimeSpan(13,0,0), Region = "Asia" },
            new Exchange { Name = "Hanoi Stock Exchange (HNX)", TimeZone = "SE Asia Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(14,30,0), LunchStart = new TimeSpan(11,30,0), LunchEnd = new TimeSpan(13,0,0), Region = "Asia" },
            new Exchange { Name = "Indonesia Stock Exchange (IDX)", TimeZone = "SE Asia Standard Time", Open = new TimeSpan(9,0,0), Close = new TimeSpan(16,0,0), LunchStart = new TimeSpan(11,30,0), LunchEnd = new TimeSpan(13,30,0), FridayLunchEnd = new TimeSpan(14,0,0), Region = "Asia" },

            // ── Pacific ────────────────────────────────────────────────────────────
            new Exchange { Name = "Australian Securities Exchange (ASX)", TimeZone = "AUS Eastern Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(16,0,0), Region = "Pacific" },
            new Exchange { Name = "Australian Securities Exchange (ASX 24 Futures)", TimeZone = "AUS Eastern Standard Time", Open = new TimeSpan(9,50,0), Close = new TimeSpan(16,30,0), Region = "Pacific" },
            new Exchange { Name = "New Zealand Exchange (NZX)", TimeZone = "New Zealand Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(16,45,0), Region = "Pacific" },
            new Exchange { Name = "PNGX Markets (Papua New Guinea)", TimeZone = "West Pacific Standard Time", Open = new TimeSpan(10,0,0), Close = new TimeSpan(16,0,0), Region = "Pacific" },
        };
    }
}
