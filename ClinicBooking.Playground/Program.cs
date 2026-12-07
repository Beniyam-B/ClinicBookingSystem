using System.Globalization;
using ClinicBooking.Api.Common;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

// Run with --demo for a ready-made run, or without it to type the patients in yourself.
bool demo = args.Contains("--demo");

var demoAnswers = new Queue<string>(new[]
{
    "Almaz Bekele",  "General",     "34",   "n", "n", "y",
    "Dawit Tesfaye", "Cardiology",  "67",   "n", "n", "n",
    "Tigist Alemu",  "Pediatrics",  "four", "n", "n", "y",
    "Hana Mekonnen", "Gynecology",  "29",   "y", "y", "n",
    "Yonas Haile",   "Dental",      "41",   "n", "n", "y",
    "Selam Kebede",  "Dermatology", "3",    "n", "n", "y",
    "Abel Worku",    "Cardiology",  "250",  "n", "n", "n",
    ""                                       // a blank name ends the run
});

string? Ask(string prompt)
{
    if (demo)
    {
        return demoAnswers.Count > 0 ? demoAnswers.Dequeue() : "";
    }

    Console.Write(prompt + ": ");
    return Console.ReadLine();
}

Console.WriteLine(demo
    ? "Demo run: seven patients with ready-made answers."
    : "Enter patients one at a time. A blank name finishes.");
Console.WriteLine();

int accepted = 0, rejected = 0, number = 0;
decimal totalBase = 0m, totalDiscount = 0m, totalRegistration = 0m, grandTotal = 0m;
var lines = new List<string>();

while (true)
{
    string? name = Ask("Patient name");
    if (string.IsNullOrWhiteSpace(name)) break;

    number++;
    string? specialty = Ask("Specialty (General, Pediatrics, Gynecology, Dermatology, Cardiology)");
    string? ageText = Ask("Age");
    string? insuredText = Ask("Insured? (y/n)");
    string? followUpText = Ask("Follow-up within 14 days? (y/n)");
    string? firstText = Ask("First visit? (y/n)");

    decimal baseFee = 0m;
    int age = 0;
    bool insured = false, followUp = false, firstVisit = false;

    // The first thing wrong with the patient, or null when everything is fine. Nothing here can throw.
    string? problem =
        !FeeCalculator.TryGetBaseFee(specialty, out baseFee) ? "unknown specialty"
        : !int.TryParse(ageText, out age) ? "age is not a number"
        : !FeeCalculator.IsValidAge(age) ? "age must be between 0 and 120"
        : !FeeCalculator.TryParseYesNo(insuredText, out insured) ? "insured must be y or n"
        : !FeeCalculator.TryParseYesNo(followUpText, out followUp) ? "follow-up must be y or n"
        : !FeeCalculator.TryParseYesNo(firstText, out firstVisit) ? "first visit must be y or n"
        : null;

    if (problem is not null)
    {
        rejected++;
        lines.Add($"{number + ".",-3}{name.Trim(),-16}REJECTED: {problem}");
        continue;
    }

    decimal rate = FeeCalculator.DiscountRate(age, insured, followUp);
    decimal discount = FeeCalculator.Round(baseFee * rate);
    decimal registration = firstVisit ? FeeCalculator.RegistrationFeeEtb : 0m;
    decimal total = baseFee - discount + registration;

    accepted++;
    totalBase += baseFee;
    totalDiscount += discount;
    totalRegistration += registration;
    grandTotal += total;

    lines.Add($"{number + ".",-3}{name.Trim(),-16}{specialty!.Trim(),-13}{age,4}{baseFee,10:N2}{discount,10:N2}{registration,8:N2}{total,10:N2}");
}

Console.WriteLine();
Console.WriteLine($"{"",-3}{"Patient",-16}{"Specialty",-13}{"Age",4}{"Base",10}{"Discount",10}{"Reg",8}{"Total",10}");
foreach (string line in lines)
{
    Console.WriteLine(line);
}
Console.WriteLine(new string('-', 74));
Console.WriteLine($"{"",-3}{"TOTAL",-16}{"",-13}{"",4}{totalBase,10:N2}{totalDiscount,10:N2}{totalRegistration,8:N2}{grandTotal,10:N2}");
Console.WriteLine($"{accepted} accepted, {rejected} rejected.");
