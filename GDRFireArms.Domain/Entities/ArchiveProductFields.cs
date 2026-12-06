namespace GDRFireArms.Domain.Entities;

// Presentation and data-integrity rules for completed historical records.
// These are not legal product classifications or authorization rules.
public static class ArchiveProductFields
{
    public static string[] For(string? product) => product switch
    {
        "Arma Lunga" or "Arma Corta" => ["ProductType", "Brand", "Model", "Caliber", "SerialNumber"],
        "Munizioni" => ["Brand", "Caliber"],
        "Polvere da lancio" or "Caricatore maggiorato" or "Artifici" or "Punta e Taglio" => ["Brand", "Model"],
        _ => []
    };

    public static bool Allows(string? product, string field) => For(product).Contains(field);

    public static string Unit(string? product) => product == "Polvere da lancio" ? "kg" : "pz";

    public static string ModelLabel(string? product) => product == "Polvere da lancio" ? "Denominazione" : "Modello";
}
