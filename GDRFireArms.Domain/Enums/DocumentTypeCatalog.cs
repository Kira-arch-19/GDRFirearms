namespace GDRFireArms.Domain.Enums;
public static class DocumentTypeCatalog
{
    public static IReadOnlyList<DocumentType> RegistrationTypes { get; } = Array.AsReadOnly(new[]
    {
        DocumentType.SportFirearmsLicense, DocumentType.HuntingFirearmsLicense,
        DocumentType.DefenseFirearmsLicense, DocumentType.Declaration,
        DocumentType.SportMembershipCard, DocumentType.Authorization, DocumentType.IdentityCard
    });
    public static bool IsRegistrable(DocumentType type) => RegistrationTypes.Contains(type);
    public static IEnumerable<DocumentType> ForEdit(DocumentType? current) =>
        current is DocumentType.Passport or DocumentType.DrivingLicense
            ? RegistrationTypes.Append(current.Value) : RegistrationTypes;
    public static string GetName(DocumentType type) => type switch
    {
        DocumentType.SportFirearmsLicense => "Porto d'armi Sportivo",
        DocumentType.HuntingFirearmsLicense => "Porto d'armi Caccia",
        DocumentType.DefenseFirearmsLicense => "Porto d'armi Difesa",
        DocumentType.Declaration => "Denuncia",
        DocumentType.SportMembershipCard => "Tessera sportiva",
        DocumentType.Authorization => "Nulla osta",
        DocumentType.IdentityCard => "Carta d'identità",
        DocumentType.Passport => "Passaporto (archivio precedente)",
        DocumentType.DrivingLicense => "Patente (archivio precedente)",
        _ => "Documento non definito"
    };
}
