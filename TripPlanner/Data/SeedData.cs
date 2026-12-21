using Microsoft.AspNetCore.Identity;
using TripPlanner.Models;

namespace TripPlanner.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        string[] roles = ["Admin", "Member"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var adminEmail = configuration["AdminUser:Email"] ?? "admin@tripplanner.ro";
        var adminPassword = configuration["AdminUser:Password"];

        if (string.IsNullOrWhiteSpace(adminPassword))
        {
            throw new InvalidOperationException(
                "Parola de admin lipsește. Seteaz-o cu: dotnet user-secrets set \"AdminUser:Password\" \"...\"");
        }


        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FirstName = "Admin",
                LastName = "TripPlanner"
            };

            var createResult = await userManager.CreateAsync(adminUser, adminPassword);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Nu s-a putut crea contul de admin: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        var demoPassword = configuration["DemoUsers:Password"];
        if (!string.IsNullOrWhiteSpace(demoPassword))
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            await SeedDemoDataAsync(db, userManager, demoPassword);
        }
    }

    private static async Task SeedDemoDataAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager, string password)
    {
        if (await userManager.FindByEmailAsync("andrei.popescu@tripplanner.ro") is not null)
        {
            return;
        }

        var andrei = await CreateDemoUserAsync(userManager, "Andrei", "Popescu", "andrei.popescu@tripplanner.ro", password);
        var ioana = await CreateDemoUserAsync(userManager, "Ioana", "Marin", "ioana.marin@tripplanner.ro", password);
        var mihai = await CreateDemoUserAsync(userManager, "Mihai", "Dumitrescu", "mihai.dumitrescu@tripplanner.ro", password);
        var elena = await CreateDemoUserAsync(userManager, "Elena", "Stan", "elena.stan@tripplanner.ro", password);
        var radu = await CreateDemoUserAsync(userManager, "Radu", "Georgescu", "radu.georgescu@tripplanner.ro", password);

        var today = DateTime.Today;

        var brasov = new Trip
        {
            Title = "Weekend la Brașov",
            Destination = "Brașov, România",
            Description = "Un weekend la munte, cu drumeție pe Tâmpa, plimbări prin Centrul Vechi și o zi la Castelul Bran.",
            StartDate = today.AddDays(3),
            EndDate = today.AddDays(5),
            OrganizerId = andrei.Id
        };
        brasov.Participants.Add(new TripParticipant { UserId = ioana.Id });
        brasov.Participants.Add(new TripParticipant { UserId = mihai.Id });
        brasov.Participants.Add(new TripParticipant { UserId = radu.Id });

        var tampa = NewActivity("Drumeție pe Tâmpa", "Urcăm pe traseul marcat până la belvedere și coborâm cu telecabina. Încălțăminte de munte și apă pentru fiecare.", today.AddDays(3).AddHours(10), 3, ActivityStatus.DeFacut, ioana, "tampa.jpg");
        tampa.Comments.Add(NewComment(andrei, "Pornim la 10 de la intrarea pe traseu, ca să prindem lumina bună sus.", 26));
        tampa.Comments.Add(NewComment(mihai, "Iau eu apă și ceva de ronțăit pentru toți.", 20));
        tampa.Comments.Add(NewComment(ioana, "Verific prognoza cu o zi înainte și vă anunț dacă mutăm drumeția.", 18));
        tampa.Comments.Add(NewComment(radu, "Am bețe de trekking în plus, dacă are cineva nevoie.", 16));
        tampa.Comments.Add(NewComment(ioana, "Super, Radu! Eu iau unul. Telecabina are program până seara, deci nu ne grăbim la coborâre.", 14));

        var cina = NewActivity("Cină în Centrul Vechi", "Masă pentru 4 persoane lângă Piața Sfatului. Confirmăm rezervarea cu o zi înainte.", today.AddDays(3).AddHours(19), 2, ActivityStatus.DeFacut, andrei, "brasov.jpg");
        cina.Comments.Add(NewComment(ioana, "Putem alege un loc cu mâncare tradițională?", 12));
        cina.Comments.Add(NewComment(andrei, "Da, am găsit unul cu sarmale și papanași.", 10));
        cina.Comments.Add(NewComment(radu, "Eu nu mănânc carne, au și variante de post?", 9));
        cina.Comments.Add(NewComment(andrei, "Au ciorbă de legume și sarmale în foi de varză cu ciuperci, ești acoperit.", 8));
        cina.Comments.Add(NewComment(mihai, "Împărțim nota la final, plătesc eu cu cardul și îmi dați după.", 7));

        var bran = NewActivity("Vizită la Castelul Bran", "Mergem cu mașina, aproximativ 30 km. Biletele de intrare se cumpără online.", today.AddDays(4).AddHours(11), 4, ActivityStatus.InDesfasurare, mihai, "bran.jpg");
        bran.Comments.Add(NewComment(radu, "Mergem cu o singură mașină sau cu două?", 15));
        bran.Comments.Add(NewComment(mihai, "Cu una singură, avem 5 locuri la mine.", 13));
        bran.Comments.Add(NewComment(andrei, "Ai reușit să iei biletele?", 6));
        bran.Comments.Add(NewComment(mihai, "Am luat trei, pe al patrulea îl iau diseară.", 4));
        bran.Comments.Add(NewComment(ioana, "La întoarcere putem opri la Râșnov, e chiar pe drum.", 3));

        var cazare = NewActivity("Rezervarea cazării", "Apartament cu 4 camere aproape de centru, pentru două nopți. Rezervarea e confirmată și plătită.", today.AddDays(-4).AddHours(18), 1, ActivityStatus.Finalizata, andrei, "cazare.jpg");
        cazare.Comments.Add(NewComment(ioana, "Are parcare? Venim cu mașina lui Mihai.", 110));
        cazare.Comments.Add(NewComment(andrei, "Are un loc de parcare inclus în preț.", 108));
        cazare.Comments.Add(NewComment(andrei, "Gata, am rezervat și am plătit. Check-in de la ora 15.", 96));
        cazare.Comments.Add(NewComment(mihai, "Perfect, îți dau partea mea până la plecare.", 90));

        brasov.Activities.Add(tampa);
        brasov.Activities.Add(cina);
        brasov.Activities.Add(bran);
        brasov.Activities.Add(cazare);

        var cluj = new Trip
        {
            Title = "City break în Cluj",
            Destination = "Cluj-Napoca, România",
            Description = "Trei zile de oraș: tur ghidat, Grădina Botanică și o excursie la Salina Turda.",
            StartDate = today.AddDays(-2),
            EndDate = today.AddDays(1),
            OrganizerId = ioana.Id
        };
        cluj.Participants.Add(new TripParticipant { UserId = andrei.Id });
        cluj.Participants.Add(new TripParticipant { UserId = elena.Id });

        var tur = NewActivity("Tur ghidat prin centrul istoric", "Piața Unirii, Biserica Sf. Mihail și străzile din jur, cu un ghid local.", today.AddDays(-2).AddHours(10), 3, ActivityStatus.Finalizata, ioana, "cluj.jpg");
        tur.Comments.Add(NewComment(ioana, "Ne vedem la 9:45 în Piața Unirii, lângă statuie.", 62));
        tur.Comments.Add(NewComment(elena, "Ajung direct din gară, s-ar putea să întârzii 5 minute.", 60));
        tur.Comments.Add(NewComment(andrei, "Ghidul a fost excelent, merită recomandat.", 30));
        tur.Comments.Add(NewComment(elena, "Am pus pozele de la tur în grupul nostru.", 28));

        var gradina = NewActivity("Grădina Botanică", "Plimbare prin Grădina Botanică și prin sera tropicală.", today.AddDays(-1).AddHours(11), 2, ActivityStatus.Finalizata, andrei, "gradina-botanica.jpg");
        gradina.Comments.Add(NewComment(andrei, "Biletele se cumpără la intrare, nu e nevoie de rezervare.", 40));
        gradina.Comments.Add(NewComment(ioana, "Grădina japoneză a fost preferata mea.", 20));
        gradina.Comments.Add(NewComment(elena, "Și sera tropicală! Merită să revenim primăvara, când e totul înflorit.", 19));

        var salina = NewActivity("Excursie la Salina Turda", "Salina e la aproximativ 30 km de Cluj. Am amânat-o din cauza ploii și trebuie reprogramată.", today.AddDays(-1).AddHours(15), 3, ActivityStatus.DeFacut, andrei, "salina-turda.jpg");
        salina.Comments.Add(NewComment(andrei, "Din cauza ploii nu mai plecăm azi, o reprogramăm.", 12));
        salina.Comments.Add(NewComment(ioana, "O mutăm mâine dimineață, înainte de plecare?", 8));
        salina.Comments.Add(NewComment(elena, "Pot să conduc eu până la Turda, plecăm la 9.", 7));
        salina.Comments.Add(NewComment(andrei, "Bine, dar luați o geacă, înăuntru sunt cam 12 grade.", 6));

        cluj.Activities.Add(tur);
        cluj.Activities.Add(gradina);
        cluj.Activities.Add(salina);

        var delta = new Trip
        {
            Title = "Aventură în Delta Dunării",
            Destination = "Crișan, Tulcea",
            Description = "Patru zile pe apă: plimbări cu barca pe canale, observarea păsărilor și mâncare pescărească.",
            StartDate = today.AddDays(20),
            EndDate = today.AddDays(24),
            OrganizerId = mihai.Id
        };
        delta.Participants.Add(new TripParticipant { UserId = andrei.Id });
        delta.Participants.Add(new TripParticipant { UserId = ioana.Id });
        delta.Participants.Add(new TripParticipant { UserId = elena.Id });

        var pensiune = NewActivity("Rezervarea pensiunii", "Căutăm o pensiune în Crișan cu masă inclusă și transfer cu barca. Avem două oferte de comparat.", today.AddDays(1).AddHours(18), 2, ActivityStatus.InDesfasurare, ioana, "pensiune.jpg");
        pensiune.Comments.Add(NewComment(ioana, "Am două oferte: una cu demipensiune și una cu pensiune completă.", 30));
        pensiune.Comments.Add(NewComment(andrei, "Pensiune completă, în Deltă nu prea ai unde să mănânci în altă parte.", 26));
        pensiune.Comments.Add(NewComment(mihai, "Prefer varianta cu transfer inclus din Tulcea.", 5));
        pensiune.Comments.Add(NewComment(elena, "De acord, și dacă se poate o cameră cu vedere spre canal.", 3));

        var bagaje = NewActivity("Lista de bagaje", "Repelent de țânțari, pălării, baterii externe și haine impermeabile.", today.AddDays(19).AddHours(20), 1, ActivityStatus.DeFacut, elena, "bagaje.jpg");
        bagaje.Comments.Add(NewComment(elena, "Am făcut lista, completați dacă am uitat ceva.", 22));
        bagaje.Comments.Add(NewComment(mihai, "Adaugă și cremă de soare, pe apă bate soarele tare.", 21));
        bagaje.Comments.Add(NewComment(ioana, "Și pungi impermeabile pentru telefoane, pentru barcă.", 18));
        bagaje.Comments.Add(NewComment(andrei, "Iau eu o trusă de prim ajutor pentru toți.", 15));

        var barca = NewActivity("Plimbare cu barca pe canale", "Tur de dimineață pe canale, cu ghid. Luăm binoclu pentru observarea păsărilor.", today.AddDays(21).AddHours(7), 5, ActivityStatus.DeFacut, mihai, "delta.jpg");
        barca.Comments.Add(NewComment(mihai, "Plecăm la 7, dimineața se văd cele mai multe păsări.", 24));
        barca.Comments.Add(NewComment(elena, "Pot să iau aparatul foto cu teleobiectiv.", 20));
        barca.Comments.Add(NewComment(andrei, "Ghidul ne poate arăta și pelicanii?", 17));
        barca.Comments.Add(NewComment(mihai, "Da, am întrebat deja, traseul trece pe lângă o colonie.", 16));

        delta.Activities.Add(pensiune);
        delta.Activities.Add(bagaje);
        delta.Activities.Add(barca);

        db.Trips.AddRange(brasov, cluj, delta);
        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> CreateDemoUserAsync(UserManager<ApplicationUser> userManager, string firstName, string lastName, string email, string password)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Nu s-a putut crea utilizatorul demo {email}: {errors}");
        }

        await userManager.AddToRoleAsync(user, "Member");
        return user;
    }

    private static Activity NewActivity(string title, string description, DateTime start, int hours, ActivityStatus status, ApplicationUser assigned, string image)
    {
        return new Activity
        {
            Title = title,
            Description = description,
            StartDate = start,
            EndDate = start.AddHours(hours),
            Status = status,
            AssignedUserId = assigned.Id,
            MediaType = MediaType.Image,
            MediaUrl = $"/images/seed/{image}"
        };
    }

    private static Comment NewComment(ApplicationUser author, string content, int hoursAgo)
    {
        return new Comment
        {
            UserId = author.Id,
            Content = content,
            CreatedAt = DateTime.UtcNow.AddHours(-hoursAgo)
        };
    }
}