#:package Attest@1.2.1
// The README demo: run with `dotnet run samples/check.cs`. It uses the package from nuget.org,
// so what it prints is what a project that adds Attest gets.
using Attest;

var validator = new CountryValidator();

Show("BE VAT       ", "BE0428759497", validator.ValidateVAT("BE0428759497", Country.BE));
Show("BE VAT       ", "BE0428759496", validator.ValidateVAT("BE0428759496", Country.BE));
Show("BE national  ", "93.05.18-223.61", validator.ValidateNationalIdentityCode("93.05.18-223.61", Country.BE));
Show("BE national  ", "93051822360", validator.ValidateNationalIdentityCode("93051822360", Country.BE));
Show("DE VAT       ", "DE136695976", validator.ValidateVAT("DE136695976", Country.DE));
Show("NL VAT       ", "NL000099998B57", validator.ValidateVAT("NL000099998B57", Country.NL));
Show("FR VAT       ", "FR68900296724", validator.ValidateVAT("FR68900296724", Country.FR));
Show("US ZIP code  ", "90210", validator.ValidateZIPCode("90210", Country.US));
Show("US ZIP code  ", "9021", validator.ValidateZIPCode("9021", Country.US));

static void Show(string what, string value, ValidationResult result) =>
    Console.WriteLine($"{what}{value,-17} {(result.IsValid ? "valid" : "invalid: " + result.ErrorMessage)}");
