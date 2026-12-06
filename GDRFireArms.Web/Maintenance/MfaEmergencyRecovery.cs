using System.Data;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GDRFireArms.Web.Maintenance;

// Not an MVC controller, never routed or called by an HTTP request.
internal static class MfaEmergencyRecovery
{
    public static async Task<int> RunAsync(IServiceProvider services, string environment)
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected || Console.IsErrorRedirected)
        {
            Console.Error.WriteLine("Usare una console interattiva privata, senza reindirizzamento o registrazione dell'output.");
            return 2;
        }
        Console.WriteLine("GDRFirearms - Recupero di emergenza 2FA");
        Console.WriteLine($"Ambiente: {environment}");
        Console.WriteLine("Solo per il gestore autorizzato del server. Fermare prima il servizio web.");
        Console.Write("Email dell'amministratore: ");
        var email = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256) return 2;

        try
        {
            await using var scope = services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var account = await users.FindByEmailAsync(email);
            if (!await Eligible(users, account))
            {
                Console.Error.WriteLine("Account non idoneo: serve un amministratore attivo, non archiviato, con 2FA gia attiva.");
                return 2;
            }
            var id = account!.Id;
            var stamp = await users.GetSecurityStampAsync(account);
            Console.WriteLine($"Account: {account.Email} ({id})");
            Console.WriteLine("ATTENZIONE: verranno invalidati il vecchio Authenticator, i codici precedenti e le sessioni.");
            Console.WriteLine("La password e l'obbligo 2FA resteranno invariati. Il nuovo codice non ha scadenza temporale nativa: usarlo subito.");
            Console.Write("Motivo dell'intervento (da annotare anche nel registro incidenti; non inserire segreti): ");
            var reason = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(reason) || reason.Length > 200)
            {
                Console.Error.WriteLine("Motivo obbligatorio, massimo 200 caratteri.");
                return 2;
            }
            // The reason is not persisted here; record it separately in the incident record.
            Console.Write($"Per confermare digita RECUPERA {id}: ");
            if (!string.Equals(Console.ReadLine(), $"RECUPERA {id}", StringComparison.Ordinal))
            {
                Console.WriteLine("Operazione annullata. Nessun dato modificato.");
                return 2;
            }
            db.ChangeTracker.Clear();
            string recoveryCode;
            await using (var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable))
            {
                account = await users.FindByIdAsync(id.ToString());
                if (!await Eligible(users, account) || !string.Equals(stamp, await users.GetSecurityStampAsync(account!), StringComparison.Ordinal))
                    throw new InvalidOperationException("Account modificato durante la conferma.");
                // The new random authenticator key is never displayed. Keep MFA enabled.
                Check(await users.ResetAuthenticatorKeyAsync(account!));
                var codes = (await users.GenerateNewTwoFactorRecoveryCodesAsync(account!, 1))?.ToArray();
                if (codes is null || codes.Length != 1 || string.IsNullOrWhiteSpace(codes[0]))
                    throw new InvalidOperationException("Generazione del codice non riuscita.");
                recoveryCode = codes[0];
                Check(await users.UpdateSecurityStampAsync(account!));
                if (!await users.GetTwoFactorEnabledAsync(account!))
                    throw new InvalidOperationException("La 2FA deve rimanere attiva.");
                var actor = $"Console server: {Environment.UserName}@{Environment.MachineName}";
                db.Set<AdministrativeAuditEvent>().Add(new AdministrativeAuditEvent
                {
                    ActorId = null,
                    ActorName = actor[..Math.Min(actor.Length, 256)],
                    Category = "Utenti e sicurezza",
                    EntityName = "ApplicationUser",
                    TargetId = id,
                    Action = "Recupero emergenza 2FA"
                });
                await db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            // Never send the code to application logs or place it in CLI arguments.
            Console.WriteLine("Recupero completato. Codice monouso (non condividere in chat, ticket o log):");
            Console.WriteLine(recoveryCode);
            Console.WriteLine("Riavviare il servizio. Accedere con password e codice di recupero, poi configurare il nuovo dispositivo entro 10 minuti.");
            Console.WriteLine("Se il codice viene smarrito prima dell'uso, ripetere la procedura. Se l'account e bloccato, attendere la scadenza del blocco.");
            return 0;
        }
        catch (Exception ex)
        {
            // No exception details: avoid disclosing connection strings or token values.
            Console.Error.WriteLine($"Recupero non completato ({ex.GetType().Name}). Verificare database e audit. Non usare eventuali codici precedenti senza verifica.");
            return 1;
        }
    }

    private static async Task<bool> Eligible(UserManager<ApplicationUser> users, ApplicationUser? account) =>
        account is not null && account.IsActive && !account.IsArchived &&
        await users.IsInRoleAsync(account, "Admin") && await users.GetTwoFactorEnabledAsync(account);

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException("Aggiornamento Identity non riuscito.");
    }
}