// Reads a customer list whose number column holds anything, and says what each number is.
// Uses the 2.0 API on main, which is not on nuget.org yet.
using Attest;

var path = args.ElementAtOrDefault(0) ?? "samples/clean-a-list/customers.csv";
foreach (var line in File.ReadLines(path).Skip(1))
{
    var cells = line.Split(',');
    var (name, country, number) = (cells[0], Enum.Parse<Country>(cells[1]), cells[2]);

    var match = Identifiers.Match(number, country, IdentifierKind.Any | IdentifierKind.PostalCode | IdentifierKind.Vat);
    var hits = match.Details.Where(d => d.Value.IsValid).Select(d => d.Key.Id).ToList();
    var closest = match.Details.Values.FirstOrDefault(r => r.Reason == Reason.InvalidChecksum);

    var answer = hits.Count > 0 ? string.Join(", ", hits)
        : closest.Type is null ? "no known number"
        : $"looks like {closest.Type.Id}, but a digit is wrong";
    Console.WriteLine($"{name,-11} {number,-16} {answer}");
}

Console.WriteLine();
foreach (var (id, value) in new[] { ("iban", "BE68 5390 0754 7034"), ("lei", "5493001KJTIIGC8Y1R12"), ("isin", "US0378331005") })
{
    var result = Identifiers.Validate(value, id);
    Console.WriteLine($"{id,-5} {value,-22} {(result.IsValid ? "valid, stored as " + result.Normalized : result.Reason)}");
}
