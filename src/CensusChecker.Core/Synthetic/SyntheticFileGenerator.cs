using System.Text;
using CensusChecker.Core.Validation;

namespace CensusChecker.Core.Synthetic;

/// <summary>
/// Makes obviously fake test files. Every UPN uses pseudo LA code 001 and establishment 0000 with a correct check letter,
/// names are "Demo" / "Pupil NNN", and the school is "Demo Primary School (synthetic)".
/// </summary>
public static class SyntheticFileGenerator
{
    public const string Header = "Term,ReferenceDate,SchoolName,Phase,UPN,FormerUPN,Surname,Forename,Sex,DOB,EntryDate";
    public const string SchoolName = "Demo Primary School (synthetic)";

    public static string FakeUpn(int serial) => Upn.WithCheckLetter($"0010000{26:00}{serial:000}");

    public static string Generate(int pupils = 20, bool seedErrors = true)
    {
        pupils = Math.Clamp(pupils, 12, 500);
        var sb = new StringBuilder();
        sb.Append(Header).Append('\n');
        for (var i = 1; i <= pupils; i++)
        {
            var upn = FakeUpn(i);
            var surname = $"Pupil {i:000}";
            var forename = "Demo";
            var sex = i % 2 == 0 ? "F" : "M";
            var dob = $"{2016 + i % 4}-0{1 + i % 9}-1{i % 9}";
            var entry = "2025-09-03";
            var school = SchoolName;
            if (seedErrors)
            {
                switch (i)
                {
                    case 2: upn = WrongCheckLetter(upn); break;     // 1510 wrong check letter
                    case 3: surname = ""; break;                    // 1580
                    case 4: forename = ""; break;                   // 1590
                    case 5: sex = "X"; break;                       // 1610
                    case 6: entry = "2026-11-02"; break;            // 1880 after the autumn reference date
                    case 7: upn = FakeUpn(1); break;                // 1520 duplicate of row 2's pupil 1
                    case 8: upn = ""; break;                        // 1500
                    case 9: surname = "Pupil 010"; dob = $"{2016 + 10 % 4}-0{1 + 10 % 9}-1{10 % 9}"; sex = "F"; break; // 1620Q matches pupil 10
                }
            }
            sb.Append(string.Join(',', "AUT", "2026-10-01", Quote(school), "PS", upn, "", Quote(surname), forename, sex, dob, entry)).Append('\n');
        }
        return sb.ToString();
    }

    public static string WrongCheckLetter(string upn)
    {
        var right = upn[0];
        var wrong = Upn.CheckLetters.First(c => c != right);
        return wrong + upn[1..];
    }

    private static string Quote(string v) => v.Contains(',') || v.Contains('"') ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
}
