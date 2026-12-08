using Attest;

var validator = new CountryValidator();

var bad = validator.ValidateVAT("BE0428759496", Country.BE);
Console.WriteLine($"BE0428759496: {(bad.IsValid ? "ok" : bad.ErrorMessage)}");

var good = validator.ValidateVAT("BE0428759497", Country.BE);
Console.WriteLine($"BE0428759497: {(good.IsValid ? "ok" : good.ErrorMessage)}");

return !bad.IsValid && good.IsValid ? 0 : 1;
