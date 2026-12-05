# เว็บปฏิทินชีวิตรายสัปดาห์

เว็บส่วนตัวสำหรับวางแผนแบบมีเวลาเริ่มและจบ ใช้ Vue และ ASP.NET Core API บน .NET 9 กับ SQL Server ปฏิทินใช้สัปดาห์จันทร์ถึงอาทิตย์ตามเวลาไทย ส่วนฐานข้อมูลเก็บวันเวลาเป็น UTC

## ตั้งค่าฐานข้อมูลและเปิดเว็บ

ใช้ .NET 9 SDK และบัญชี SQL Server ที่สร้างฐานข้อมูลหรือใช้ migration กับฐานข้อมูลที่เตรียมไว้ได้ ค่าเริ่มต้นใช้ SQL Server Express ที่ `.\SQLEXPRESS` ผ่าน Windows Authentication และใช้ฐานข้อมูลชื่อ `WeeklyCalendar`

รันจากโฟลเดอร์โปรเจกต์ใน PowerShell

```powershell
dotnet tool install --global dotnet-ef --version 9.0.23
dotnet build WeeklyCalendar.slnx
dotnet ef database update --project WeeklyCalendar.Infrastructure --startup-project WeeklyCalendar.Web
dotnet run --project WeeklyCalendar.Web --urls http://localhost:5276
```

API ใช้พอร์ต 5276 ให้เปิด PowerShell อีกหน้าต่างจากรากโปรเจกต์เพื่อเปิด Vue

```powershell
Set-Location frontend
npm ci
npm run dev -- --host localhost --port 5173
```

เปิด [ปฏิทินที่ localhost:5173](http://localhost:5173) Vite จะส่งคำขอ `/api` ไปยังพอร์ต 5276

หากใช้ SQL Server คนละ instance ให้ตั้งค่า `ConnectionStrings__Calendar` ใน PowerShell ก่อนใช้ migration และเปิดเว็บ ตัวอย่างสำหรับ Windows Authentication บนเครื่องพัฒนา

```powershell
$env:ConnectionStrings__Calendar = 'Server=localhost;Database=WeeklyCalendar;Integrated Security=True;TrustServerCertificate=True'
```

หากต้องใช้ SQL Authentication ให้ใส่ข้อมูลรับรองไว้ในตัวแปรสภาพแวดล้อมหรือ .NET User Secrets ของโปรเจกต์ `WeeklyCalendar.Web` หากใช้ User Secrets ให้ตั้ง `$env:ASPNETCORE_ENVIRONMENT = 'Development'` ก่อนรันคำสั่ง EF และเปิดเว็บ เว็บรุ่นนี้ใช้สำหรับผู้ใช้คนเดียวบนเครื่องและไม่มีหน้าลงชื่อเข้าใช้

## เพิ่มหมวดใน SQL Server

migration เพิ่มหมวดงาน สุขภาพ ส่วนตัว และการเรียนรู้ให้โดยอัตโนมัติ การเพิ่มหมวดใช้ UUID v7 จาก .NET 9 โดยสร้างค่าใน PowerShell 7.5 ขึ้นไปด้วย `[Guid]::CreateVersion7()` หรือเรียก `Guid.CreateVersion7()` จาก C# บน .NET 9 จากนั้นใช้ค่าที่ได้กับคำสั่ง SQL ในฐานข้อมูลปฏิทิน

```sql
INSERT INTO dbo.categories (id, name, color)
VALUES ('<UUID-v7>', N'ครอบครัว', '#7254B3');
```

เก็บหมวดเข้าคลังโดยตั้ง `archived_at` เป็น `SYSUTCDATETIME()` แผนเดิมยังแสดงหมวดนี้และแก้ไขฟิลด์อื่นได้ ส่วนตัวเลือกสำหรับแผนใหม่จะแสดงเฉพาะหมวดที่ใช้งานอยู่ ประวัติเก็บชื่อและสีหมวด ณ เวลาที่บันทึกแต่ละฉบับ

## ตรวจการใช้งานกับฐานข้อมูลทดสอบ

รัน .NET unit tests ด้วย `dotnet test WeeklyCalendar.slnx` จากรากโปรเจกต์

เปิดโฟลเดอร์ `bruno` ใน Bruno แล้วเลือก environment **Local** รัน collection ตามลำดับเพื่อสร้าง แก้ไข ตรวจ ETag ดูประวัติ และลบแผนทดสอบ หรือรัน `bru run --env Local` จากโฟลเดอร์ `bruno` หากติดตั้ง Bruno CLI อยู่แล้ว หลังจบรอบ ประวัติของแผนทดสอบยังอยู่ในฐานข้อมูลตามกติกา soft delete

- ใช้ชื่อฐานข้อมูลทดสอบใน `ConnectionStrings__Calendar` แล้วรัน migration เริ่มจากฐานข้อมูลว่าง ตรวจว่ามีสามตารางและหมวดเริ่มต้นสี่หมวด ติดตามการเปลี่ยนแปลงผ่าน `plan_revisions`
- กดช่องว่างในปฏิทิน เพิ่มแผน แล้วเปิดแผนในสองแท็บ บันทึกจากแท็บแรกและลองบันทึกจากแท็บเดิมอีกแท็บ ควรเห็นข้อความให้เปิดข้อมูลล่าสุด
- ลบแผนโดยยืนยันชื่อกิจกรรม ปฏิทินต้องซ่อนแผนและหน้า **แผนที่ลบแล้ว** ต้องเปิดประวัติสร้าง แก้ไข และลบได้
- เพิ่มแผนที่คร่อมเที่ยงคืนหรือเที่ยงคืนก่อนวันจันทร์ แล้วเปิดวันหรือสัปดาห์ข้างเคียง ตรวจว่าแผนอยู่เฉพาะช่วงที่คาบเกี่ยว ลองเพิ่มสองแผนที่เวลาซ้อนกัน ตรวจว่าการ์ดอยู่ข้างกันและยอดรวมสัปดาห์นับช่วงซ้อนครั้งเดียว
- ทดสอบการย้อนธุรกรรมในฐานข้อมูลทดสอบโดยเพิ่ม CHECK constraint ชั่วคราวบน `plan_revisions` ให้ปฏิเสธชื่อแผนทดสอบใน JSON จากนั้นลองสร้างหรือแก้แผนใช้ชื่อนั้น ควรเห็นข้อความแจ้งว่าบันทึกไม่สำเร็จ และแถวของแผนกับประวัติต้องอยู่ในสถานะก่อนส่งคำขอ

```sql
ALTER TABLE dbo.plan_revisions ADD CONSTRAINT CK_QA_RejectRevision
CHECK (JSON_VALUE(snapshot, '$.title') <> N'QA rollback sentinel');

-- ทดสอบจากฟอร์มด้วยชื่อ QA rollback sentinel แล้วลบ constraint ทดสอบ
ALTER TABLE dbo.plan_revisions DROP CONSTRAINT CK_QA_RejectRevision;
```
