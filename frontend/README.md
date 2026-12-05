# ตารางชีวิต · Vue

ใช้ Node.js 22.12 ขึ้นไปในสาย 22 หรือใช้ Node.js 24/26 รันคำสั่งจากโฟลเดอร์ `frontend/`

## เปิดตารางแม่แบบ

```powershell
npm ci
npm run dev
```

เปิด [http://localhost:5173](http://localhost:5173) ตารางแม่แบบจันทร์ถึงอาทิตย์เริ่มจาก `routine-master-data.json` ที่รากโปรเจกต์ กดการ์ดเพื่อแก้ไขแผนประจำและดูประวัติ การแก้ไขหรือลบมีผลกับทุกวันที่กำหนดไว้ในแผนนั้น ประวัติของแผนที่ลบแล้วเปิดได้จาก **แผนที่ลบแล้ว**

ตารางแม่แบบบันทึกแผนและประวัติใน `localStorage` ของเบราว์เซอร์และ URL ที่เปิดใช้ ข้อมูลอยู่ข้ามการรีโหลด แต่แยกกันตามโปรไฟล์เบราว์เซอร์และ origin โดยไม่ใช้ API หรือฐานข้อมูล

ใส่ **รายละเอียด** ได้ตอนเพิ่มหรือแก้ไขแผน ข้อความเดียวกันจะแสดงทุกวันที่มีกิจกรรมนั้น และเปิดดูข้อความก่อนแก้ไขได้จาก **ดูประวัติ**

## API ของปฏิทินแบบลงวันที่

โค้ดสำหรับปฏิทินแบบลงวันที่อยู่ใน `src/calendar/CalendarPage.vue` ส่วนหน้าแรกใช้ `MasterCalendar.vue`

```powershell
$env:CALENDAR_API_TARGET = 'http://localhost:5276'
npm run dev
```

เมื่อใช้ปฏิทินแบบลงวันที่ Vite จะส่งคำขอไปยัง `/api` โดย Vite ส่งต่อไปยัง `CALENDAR_API_TARGET` ถ้าไม่ตั้งค่าจะใช้ `http://localhost:5276` ซึ่งตรงกับพอร์ตในคู่มือของโปรเจกต์ .NET เมื่อ build สำหรับใช้งานจริง ให้บริการไฟล์จาก `dist/` และส่งเส้นทาง `/api` ไปที่ ASP.NET Core บน origin เดียวกัน

ตัวเรียก API ใน `src/calendar/api.ts` ใช้ DTO ใน `src/calendar/types.ts`

- `GET /api/plans?weekStart=YYYY-MM-DD&includeDeleted=true` ตอบอาร์เรย์แผนที่คาบช่วงสัปดาห์ มี `id`, `title`, `categoryId`, `startsAt`, `endsAt`, `notes`, `rowVersion` และ `deletedAt` โดย `deletedAt` เป็น `null` สำหรับแผนที่ยังอยู่
- `GET /api/categories` ตอบอาร์เรย์หมวด มี `id`, `name`, `color` แบบ `#RRGGBB` และ `archived` รวมหมวดเก็บเข้าคลังเพื่อแสดงแผนเดิม
- `POST /api/plans` และ `PUT /api/plans/{id}` รับ `title`, `categoryId`, `startsAt`, `endsAt` และ `notes` ค่าเวลาเป็น ISO 8601 UTC ทั้งขาเข้าและขาออก คำขอ `PUT` และ `DELETE /api/plans/{id}` ส่ง `rowVersion` แบบ ETag ใน `If-Match` และหน้าจอจัดการกรณี HTTP 409/412
- `GET /api/plans/{id}/revisions` ตอบอาร์เรย์ประวัติ มี `number`, `action`, `recordedAt` และ `snapshot` ที่มีข้อมูลแผนพร้อม `categoryName` และ `categoryColor` เส้นทางนี้ใช้ได้กับแผนที่ลบแล้วด้วย

## ตรวจงานหน้าบ้าน

```powershell
npm run format:check
npm run lint
npm run typecheck
npm run build
npm test
npx playwright install chromium
npm run test:e2e
```

Playwright เปิด Vite และทดสอบตารางแม่แบบขนาดเดสก์ท็อปกับมือถือ หากต้องการใช้ Edge ที่ติดตั้งบน Windows ให้ตั้ง `$env:PLAYWRIGHT_CHANNEL = 'msedge'` แล้วรัน `npm run test:e2e`
