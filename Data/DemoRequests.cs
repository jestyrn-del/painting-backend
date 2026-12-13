using Engineering_backend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Engineering_backend.Data;

public static class DemoRequests
{
    public static async Task Seed(ApplicationDbContext db)
    {
        string[] names = ["Анна Белова", "Иван Орлов", "Алёна Зайцева", "Пётр Соловьёв", "Елена Волкова", "Олег Смирнов", "Мария Соколова"];
        string[] statuses = ["New", "InProgress", "Completed", "Cancelled"];
        string[] forms = ["callback", "calculation", "production_visit"];
        var now = DateTime.UtcNow;
        for (int n = 1; n <= 48; n++)
        {
            var id = Guid.Parse($"de000000-0000-4000-8000-{n:D12}");
            if (await db.Requests.AnyAsync(x => x.Id == id)) continue;
            var created = now.AddHours(-n * 7);
            var row = new ApplicationRequest
            {
                Id = id, Name = names[n % names.Length], Phone = $"+7 (000) 000-00-{n:D2}",
                FormType = forms[n % 3], Status = statuses[n % 4], CreatedAt = created,
                PrivacyConsent = true, ArchivedAt = n % 4 >= 2 ? created.AddHours(1) : null,
                Comment = (n % 3) switch
                {
                    0 => "Перезвоните, пожалуйста, после 14:00.",
                    1 => "Нужна оценка стоимости покраски партии металлических деталей с подготовкой поверхности и доставкой.",
                    _ => "Хотим посмотреть производство и обсудить сроки заказа."
                }
            };
            if (n % 3 == 1)
            {
                row.Email = $"client{n}@example.test";
                row.CalculationDetails = new() { Direction = n % 5 == 0 ? "Подготовка поверхности" : "Покраска", EquipmentType = "Металлоконструкции" };
            }
            if (n % 3 == 2)
                row.ProductionVisitDetails = new() { VisitDate = DateOnly.FromDateTime(now.AddDays(n)), VisitTime = n % 2 == 0 ? "morning" : "afternoon" };
            db.Requests.Add(row);
        }
        Console.WriteLine($"Added demo rows: {await db.SaveChangesAsync()}");
    }
}
