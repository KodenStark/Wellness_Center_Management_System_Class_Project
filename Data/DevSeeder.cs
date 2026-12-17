using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wellness_Center_Management_System_Class_Project.Models;
using static Wellness_Center_Management_System_Class_Project.Models.Enums;

namespace Wellness_Center_Management_System_Class_Project.Data
{
    // Development-only demo data. Program.cs calls this only when app.Environment.IsDevelopment() is true.
    // It does nothing if the demo business already exists, so it is safe to run on every start.
    public static class DevSeeder
    {
        // Every seeded login uses this password. Development only.
        public const string DevPassword = "Password123!";

        private const string DemoLegalName = "Prairie Wellness Center LLC";
        private static readonly TimeZoneInfo Central = TimeZoneInfo.FindSystemTimeZoneById("America/Chicago");

        public static async Task SeedAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<AppDbContext>();
            var users = services.GetRequiredService<UserManager<UserAccount>>();
            var tenant = services.GetRequiredService<TenantContext>();

            // The test owner is created first so it can be linked to the demo business.
            var owner = await EnsureAccountAsync(users, "test@wms.local", "Test", "Owner", UserRole.Owner, null);

            // Query filters hide every row when no business is set, so check without them.
            var existing = await db.Businesses.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.LegalName == DemoLegalName);
            if (existing is not null)
            {
                // The demo business was seeded before inventory existed, so add inventory on its own if it's missing.
                tenant.BusinessId = existing.BusinessID;
                tenant.ActorAccountId = owner.Id;
                tenant.ActorEmail = owner.Email;
                await SeedInventoryAsync(db, existing);
                return;
            }

            // Step 1: the business. Adding a business works before a tenant is set, the same as registration.
            var business = new Business
            {
                BusinessID = Guid.NewGuid(),
                LegalName = DemoLegalName,
                DisplayName = "Prairie Wellness",
                TimeZone = "America/Chicago",
                SubscriptionActive = true,
                HIPPAStatus = false,
                ReminderLeadHours = 24
            };
            db.Businesses.Add(business);
            await db.SaveChangesAsync();

            owner.BusinessID = business.BusinessID;
            await users.UpdateAsync(owner);

            // Step 2: every row below belongs to this business, so the write checks need the tenant set to it.
            tenant.BusinessId = business.BusinessID;
            tenant.ActorAccountId = owner.Id;
            tenant.ActorEmail = owner.Email;

            var bid = business.BusinessID;

            var manager = await EnsureAccountAsync(users, "manager@wms.local", "Morgan", "Lee", UserRole.Manager, bid);
            var frontDesk = await EnsureAccountAsync(users, "frontdesk@wms.local", "Jordan", "Reyes", UserRole.SupportStaff, bid);
            var ava = await EnsureAccountAsync(users, "ava.chen@wms.local", "Ava", "Chen", UserRole.ServiceProvider, bid);
            var ben = await EnsureAccountAsync(users, "ben.carter@wms.local", "Ben", "Carter", UserRole.ServiceProvider, bid);
            var priya = await EnsureAccountAsync(users, "priya.patel@wms.local", "Priya", "Patel", UserRole.ServiceProvider, bid);
            var sam = await EnsureAccountAsync(users, "sam.ortiz@wms.local", "Sam", "Ortiz", UserRole.ServiceProvider, bid);

            // Step 3: locations and resources. The top bar's location dropdown uses these same two names.
            var downtown = NewLocation(business, "Downtown", "100 Main Ave, Fargo, ND 58102", "Mon-Fri 6am-9pm; Sat-Sun 8am-6pm");
            var westside = NewLocation(business, "Westside", "4200 12th Ave S, Fargo, ND 58103", "Mon-Fri 7am-8pm; Sat 8am-4pm; Sun closed");
            db.Locations.AddRange(downtown, westside);

            var studioA = NewResource(business, downtown, "Studio Room A", ResourceType.Room);
            var massage1 = NewResource(business, downtown, "Massage Room 1", ResourceType.Room);
            var treadmill1 = NewResource(business, downtown, "Treadmill 1", ResourceType.Equipment);
            var yogaStudio = NewResource(business, westside, "Yoga Studio", ResourceType.Room);
            var massage2 = NewResource(business, westside, "Massage Room 2", ResourceType.Room);
            db.Resources.AddRange(studioA, massage1, treadmill1, yogaStudio, massage2);

            // Step 4: services, and which providers can deliver each one.
            var vinyasa = NewService(business, "Vinyasa Yoga", 60, 1800, 24, 1000, false, true);
            var groupFitness = NewService(business, "Group Fitness Class", 50, 1200, 12, null, false, true);
            var deepTissue = NewService(business, "Deep Tissue Massage", 60, 8500, 24, 5000, true, true);
            var swedish = NewService(business, "Swedish Massage", 30, 4500, 24, 2500, false, true);
            var training = NewService(business, "Personal Training", 45, 6000, 12, 3000, false, true);
            var legacy = NewService(business, "Legacy Cupping", 30, 3500, 24, null, false, false);
            db.Services.AddRange(vinyasa, groupFitness, deepTissue, swedish, training, legacy);

            // Step 5: staff. Sam Ortiz is a former employee, so the inactive case is covered too.
            var ownerStaff = NewStaff(business, owner, "Test Owner", true, null);
            var managerStaff = NewStaff(business, manager, "Morgan Lee", true, null);
            var frontDeskStaff = NewStaff(business, frontDesk, "Jordan Reyes", false, null);
            var avaStaff = NewStaff(business, ava, "Ava Chen", false, null);
            var benStaff = NewStaff(business, ben, "Ben Carter", true, null);
            var priyaStaff = NewStaff(business, priya, "Priya Patel", false, null);
            var samStaff = NewStaff(business, sam, "Sam Ortiz", false, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-90)));
            db.StaffMembers.AddRange(ownerStaff, managerStaff, frontDeskStaff, avaStaff, benStaff, priyaStaff, samStaff);

            ownerStaff.Locations.AddRange(new[] { downtown, westside });
            managerStaff.Locations.AddRange(new[] { downtown, westside });
            frontDeskStaff.Locations.Add(downtown);
            avaStaff.Locations.Add(westside);
            benStaff.Locations.AddRange(new[] { downtown, westside });
            priyaStaff.Locations.Add(downtown);
            samStaff.Locations.Add(westside);

            vinyasa.EligibleProviders.Add(avaStaff);
            groupFitness.EligibleProviders.Add(priyaStaff);
            deepTissue.EligibleProviders.Add(benStaff);
            swedish.EligibleProviders.Add(benStaff);
            training.EligibleProviders.Add(priyaStaff);
            legacy.EligibleProviders.Add(samStaff);

            // Step 6: clients. Client accounts are optional, so these have none.
            var maria = NewClient(business, "Maria", "Gonzalez", new DateOnly(1988, 3, 14), "maria.gonzalez@example.com", "701-555-0101", marketing: true, smsConsent: true);
            var liam = NewClient(business, "Liam", "Thompson", new DateOnly(1995, 7, 2), "liam.thompson@example.com", "701-555-0102");
            var hannah = NewClient(business, "Hannah", "Kim", new DateOnly(1991, 11, 22), "hannah.kim@example.com", "701-555-0103", marketing: true);
            var omar = NewClient(business, "Omar", "Haddad", new DateOnly(1983, 1, 30), "omar.haddad@example.com", "701-555-0104", smsConsent: true);
            var grace = NewClient(business, "Grace", "Olson", new DateOnly(1999, 5, 9), "grace.olson@example.com", "701-555-0105", emailOptOut: true);
            var derek = NewClient(business, "Derek", "Walsh", new DateOnly(1979, 9, 17), "derek.walsh@example.com", "701-555-0106");
            db.Clients.AddRange(maria, liam, hannah, omar, grace, derek);

            // Times are entered in Central time and stored in UTC.
            var today = TimeZoneInfo.ConvertTime(DateTime.UtcNow, Central).Date;
            DateTime At(int dayOffset, int hour, int minute = 0) =>
                TimeZoneInfo.ConvertTimeToUtc(today.AddDays(dayOffset).AddHours(hour).AddMinutes(minute), Central);

            // Step 7: class sessions. Yesterday's fitness class has a roster; tomorrow's yoga class has Grace booked.
            var yesterdayFitness = NewClassSession(business, downtown, groupFitness, priyaStaff, At(-1, 18), At(-1, 18, 50), 20);
            var tomorrowVinyasa = NewClassSession(business, westside, vinyasa, avaStaff, At(1, 9), At(1, 10), 15);
            var upcomingFitness = NewClassSession(business, downtown, groupFitness, priyaStaff, At(2, 18), At(2, 18, 50), 20);
            db.ClassSessions.AddRange(yesterdayFitness, tomorrowVinyasa, upcomingFitness);

            // Step 8: bookings in several statuses, with resources and deposits.
            var mariaPast = NewBooking(business, downtown, maria, deepTissue, benStaff, At(-1, 10), At(-1, 11), BookingStatus.Completed, BookingChannel.InPerson, owner.Id);
            var liamNoShow = NewBooking(business, downtown, liam, swedish, benStaff, At(-1, 13), At(-1, 13, 30), BookingStatus.NoShow, BookingChannel.Online, owner.Id, 2500);
            var hannahCancelled = NewBooking(business, downtown, hannah, training, priyaStaff, At(-4, 15), At(-4, 15, 45), BookingStatus.Cancelled, BookingChannel.Online, owner.Id);
            var gracePastClass = NewBooking(business, downtown, grace, groupFitness, priyaStaff, At(-1, 18), At(-1, 18, 50), BookingStatus.Completed, BookingChannel.Online, owner.Id, null, yesterdayFitness);
            var derekToday = NewBooking(business, downtown, derek, training, priyaStaff, At(0, 9), At(0, 9, 45), BookingStatus.CheckedIn, BookingChannel.InPerson, frontDesk.Id);
            var omarTomorrow = NewBooking(business, downtown, omar, swedish, benStaff, At(1, 10), At(1, 10, 30), BookingStatus.Confirmed, BookingChannel.Online, owner.Id, 2500);
            var graceTomorrowClass = NewBooking(business, westside, grace, vinyasa, avaStaff, At(1, 9), At(1, 10), BookingStatus.Confirmed, BookingChannel.Online, owner.Id, null, tomorrowVinyasa);
            var mariaInFiveDays = NewBooking(business, westside, maria, deepTissue, benStaff, At(5, 14), At(5, 15), BookingStatus.Confirmed, BookingChannel.InPerson, owner.Id, 5000);
            var derekInThreeDays = NewBooking(business, downtown, derek, training, priyaStaff, At(3, 17), At(3, 17, 45), BookingStatus.Confirmed, BookingChannel.InPerson, owner.Id, 3000);

            mariaPast.Resources.Add(massage1);
            liamNoShow.Resources.Add(massage1);
            hannahCancelled.Resources.Add(treadmill1);
            gracePastClass.Resources.Add(studioA);
            derekToday.Resources.Add(treadmill1);
            omarTomorrow.Resources.Add(massage1);
            graceTomorrowClass.Resources.Add(yogaStudio);
            mariaInFiveDays.Resources.Add(massage2);
            derekInThreeDays.Resources.Add(treadmill1);

            db.Bookings.AddRange(mariaPast, liamNoShow, hannahCancelled, gracePastClass, derekToday,
                omarTomorrow, graceTomorrowClass, mariaInFiveDays, derekInThreeDays);

            // Step 9: check-ins for the bookings that have started.
            db.CheckIns.AddRange(
                NewCheckIn(business, mariaPast, At(-1, 9, 55), frontDesk.Id, CheckInSource.FrontDesk),
                NewCheckIn(business, gracePastClass, At(-1, 17, 55), owner.Id, CheckInSource.SelfService),
                NewCheckIn(business, derekToday, At(0, 8, 58), frontDesk.Id, CheckInSource.FrontDesk));

            // Step 10: messages that were already sent, failed, or are still queued.
            db.Messages.AddRange(
                NewMessage(business, omar, omarTomorrow, MessageChannel.Email, MessageKind.Confirmation, MessageStatus.Sent,
                    "Your massage with Ben Carter is booked for tomorrow at 10:00 AM at Downtown.", At(-2, 9), At(-2, 9, 1)),
                NewMessage(business, omar, omarTomorrow, MessageChannel.Text, MessageKind.Reminder, MessageStatus.Queued,
                    "Reminder: your massage with Ben Carter is tomorrow at 10:00 AM at Downtown.", DateTime.UtcNow),
                NewMessage(business, liam, liamNoShow, MessageChannel.Email, MessageKind.Reminder, MessageStatus.Failed,
                    "Reminder: your massage with Ben Carter is tomorrow at 1:00 PM at Downtown.", At(-2, 9), null, "Mailbox not found", 3),
                NewMessage(business, grace, graceTomorrowClass, MessageChannel.Email, MessageKind.Confirmation, MessageStatus.Sent,
                    "You're booked for Vinyasa Yoga tomorrow at 9:00 AM at Westside.", At(-3, 12), At(-3, 12, 1)));

            // Step 11: one sample audit entry, so the audit page has something to show.
            db.AuditLogEntries.Add(new AuditLogEntry
            {
                AuditLogEntryId = Guid.NewGuid(),
                BusinessId = bid,
                ActorAccountId = null,
                ActorEmail = "frontdesk@wms.local",
                Action = "SignInFailed: wrong password",
                ObjectType = "UserAccount",
                ObjectId = frontDesk.Id,
                AtUtc = DateTime.UtcNow.AddDays(-1)
            });

            await db.SaveChangesAsync();

            // Step 12: inventory for both locations.
            await SeedInventoryAsync(db, business);
        }

        // Adds supplies and retail stock to the Downtown and Westside locations.
        // Skips if the business already has inventory, so it is safe to run on every start.
        // Some items are deliberately low or out of stock so the inventory page shows those states.
        private static async Task SeedInventoryAsync(AppDbContext db, Business business)
        {
            if (await db.InventoryItems.AnyAsync())
                return;

            var locations = await db.Locations.ToListAsync();
            var downtown = locations.FirstOrDefault(l => l.Name == "Downtown");
            var westside = locations.FirstOrDefault(l => l.Name == "Westside");
            if (downtown is null || westside is null)
                return;

            var now = DateTime.UtcNow;

            db.InventoryItems.AddRange(
                // Downtown
                NewInventoryItem(business, downtown, "Unscented Massage Oil", "MSG-OIL-01", "Massage Supplies", "bottle", 18, 6, 1299, "Bodywork Supply Co.", now.AddDays(-12), "1 gallon pump bottle, hypoallergenic."),
                NewInventoryItem(business, downtown, "Massage Table Sheets", "MSG-SHT-01", "Linens", "set", 40, 15, 1850, "Spa Linen Direct", now.AddDays(-30), "Flannel fitted sheet and face cradle cover."),
                NewInventoryItem(business, downtown, "Hand Towels", "LIN-TWL-01", "Linens", "dozen", 4, 5, 2400, "Spa Linen Direct", now.AddDays(-45), "White cotton, 16 x 27 in."),
                NewInventoryItem(business, downtown, "Lavender Essential Oil", "AROMA-LAV", "Aromatherapy", "bottle", 0, 3, 1575, "Pure Botanicals", now.AddDays(-60), "15 ml, used in Swedish massage add-on."),
                NewInventoryItem(business, downtown, "Resistance Bands (Set of 5)", "FIT-BND-05", "Fitness Equipment", "set", 12, 4, 2299, "FitGear Wholesale", now.AddDays(-20), "Light to extra heavy."),
                NewInventoryItem(business, downtown, "Surface Disinfectant Wipes", "CLN-WIP-01", "Cleaning", "canister", 9, 10, 749, "CleanPro Supply", now.AddDays(-7), "Hospital-grade, 160 wipes."),
                NewInventoryItem(business, downtown, "Protein Bars", "RET-BAR-01", "Retail", "box", 22, 8, 1999, "NutriSnack Distributors", now.AddDays(-5), "Box of 12, sold at front desk."),

                // Westside
                NewInventoryItem(business, westside, "Yoga Mats", "YOGA-MAT-01", "Fitness Equipment", "each", 25, 10, 2850, "FitGear Wholesale", now.AddDays(-90), "6 mm, non-slip, loaner mats for class."),
                NewInventoryItem(business, westside, "Yoga Blocks", "YOGA-BLK-01", "Fitness Equipment", "pair", 3, 8, 1400, "FitGear Wholesale", now.AddDays(-90), "Cork, 9 x 6 x 4 in."),
                NewInventoryItem(business, westside, "Unscented Massage Oil", "MSG-OIL-01", "Massage Supplies", "bottle", 2, 4, 1299, "Bodywork Supply Co.", now.AddDays(-40), "1 gallon pump bottle, hypoallergenic."),
                NewInventoryItem(business, westside, "Eucalyptus Essential Oil", "AROMA-EUC", "Aromatherapy", "bottle", 7, 3, 1450, "Pure Botanicals", now.AddDays(-15), "15 ml."),
                NewInventoryItem(business, westside, "Branded Water Bottles", "RET-BTL-01", "Retail", "each", 36, 10, 650, "PromoPrint Inc.", now.AddDays(-25), "24 oz, Prairie Wellness logo."),
                NewInventoryItem(business, westside, "Mat Cleaner Spray", "CLN-MAT-01", "Cleaning", "bottle", 0, 4, 899, "CleanPro Supply", now.AddDays(-50), "Natural tea tree formula."));

            await db.SaveChangesAsync();
        }

        // Creates a login if it doesn't exist. Identity hashes the password for us.
        private static async Task<UserAccount> EnsureAccountAsync(UserManager<UserAccount> users, string email, string first, string last, UserRole role, Guid? businessId)
        {
            var existing = await users.FindByEmailAsync(email);
            if (existing is not null)
                return existing;

            var account = new UserAccount
            {
                UserName = email,
                Email = email,
                FirstName = first,
                LastName = last,
                Role = role,
                BusinessID = businessId,
                Status = AccountStatus.Active
            };

            var result = await users.CreateAsync(account, DevPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Could not create {email}: {string.Join(" ", result.Errors.Select(e => e.Description))}");

            return account;
        }

        private static Location NewLocation(Business business, string name, string address, string hours) => new()
        {
            LocationID = Guid.NewGuid(),
            BusinessID = business.BusinessID,
            Name = name,
            Address = address,
            TimeZone = "America/Chicago",
            Hours = hours,
            IsActive = true
        };

        private static Resource NewResource(Business business, Location location, string name, ResourceType type) => new()
        {
            ResourceId = Guid.NewGuid(),
            BusinessId = business.BusinessID,
            LocationId = location.LocationID,
            Name = name,
            Type = type,
            IsActive = true
        };

        private static Service NewService(Business business, string name, int minutes, long priceCents, int cancelHours, long? noShowCents, bool intake, bool active) => new()
        {
            ServiceId = Guid.NewGuid(),
            BusinessId = business.BusinessID,
            Name = name,
            DurationMinutes = minutes,
            PriceCents = priceCents,
            CancellationWindowHours = cancelHours,
            NoShowFeeCents = noShowCents,
            RequiresIntakeForm = intake,
            IsActive = active
        };

        private static StaffMember NewStaff(Business business, UserAccount account, string displayName, bool payroll, DateOnly? inactiveSince) => new()
        {
            StaffId = Guid.NewGuid(),
            BusinessId = business.BusinessID,
            AccountId = account.Id,
            DisplayName = displayName,
            PayrollPermission = payroll,
            InactiveSince = inactiveSince
        };

        private static Client NewClient(Business business, string first, string last, DateOnly dob, string email, string phone,
            bool marketing = false, bool smsConsent = false, bool emailOptOut = false) => new()
        {
            ClientId = Guid.NewGuid(),
            BusinessId = business.BusinessID,
            FirstName = first,
            LastName = last,
            DateOfBirth = dob,
            Email = email,
            Phone = phone,
            MarketingOptIn = marketing,
            SmsConsentAtUtc = smsConsent ? DateTime.UtcNow.AddDays(-60) : null,
            EmailOptOutAtUtc = emailOptOut ? DateTime.UtcNow.AddDays(-10) : null,
            IsActive = true
        };

        private static ClassSession NewClassSession(Business business, Location location, Service service, StaffMember instructor, DateTime start, DateTime end, int capacity) => new()
        {
            ClassSessionId = Guid.NewGuid(),
            BusinessId = business.BusinessID,
            LocationId = location.LocationID,
            ServiceId = service.ServiceId,
            InstructorStaffId = instructor.StaffId,
            StartUtc = start,
            EndUtc = end,
            Capacity = capacity,
            IsVirtual = false
        };

        private static Booking NewBooking(Business business, Location location, Client client, Service service, StaffMember provider,
            DateTime start, DateTime end, BookingStatus status, BookingChannel channel, Guid createdBy,
            long? depositCents = null, ClassSession? session = null) => new()
        {
            BookingId = Guid.NewGuid(),
            BusinessId = business.BusinessID,
            LocationId = location.LocationID,
            ClientId = client.ClientId,
            ServiceId = service.ServiceId,
            ProviderStaffId = provider.StaffId,
            ClassSessionId = session?.ClassSessionId,
            StartUtc = start,
            EndUtc = end,
            Status = status,
            Channel = channel,
            DepositCents = depositCents,
            CreatedByAccountId = createdBy,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-3)
        };

        private static CheckIn NewCheckIn(Business business, Booking booking, DateTime at, Guid byAccount, CheckInSource source) => new()
        {
            CheckInId = Guid.NewGuid(),
            BusinessId = business.BusinessID,
            BookingId = booking.BookingId,
            CheckedInAtUtc = at,
            CheckedInByAccountId = byAccount,
            Source = source
        };

        private static InventoryItem NewInventoryItem(Business business, Location location, string name, string sku, string category, string unit,
            int onHand, int reorderLevel, long unitCostCents, string supplier, DateTime lastRestocked, string description) => new()
        {
            InventoryItemId = Guid.NewGuid(),
            BusinessId = business.BusinessID,
            LocationId = location.LocationID,
            Name = name,
            Sku = sku,
            Category = category,
            Description = description,
            Supplier = supplier,
            Unit = unit,
            QuantityOnHand = onHand,
            ReorderLevel = reorderLevel,
            UnitCostCents = unitCostCents,
            LastRestockedUtc = lastRestocked,
            IsActive = true
        };

        private static Message NewMessage(Business business, Client client, Booking booking, MessageChannel channel, MessageKind kind,
            MessageStatus status, string body, DateTime createdAt, DateTime? sentAt = null, string? lastError = null, int retries = 0) => new()
        {
            MessageId = Guid.NewGuid(),
            BusinessId = business.BusinessID,
            ClientId = client.ClientId,
            BookingId = booking.BookingId,
            Channel = channel,
            Kind = kind,
            Status = status,
            RetryCount = retries,
            Body = body,
            LastError = lastError,
            CreatedAtUtc = createdAt,
            SentAtUtc = sentAt
        };
    }
}
