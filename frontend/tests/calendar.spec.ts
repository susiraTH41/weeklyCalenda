import { expect, test } from '@playwright/test'

test('shows the master week with weekday names and no dates', async ({
  page,
  isMobile,
}) => {
  const apiRequests: string[] = []
  page.on('request', (request) => {
    if (new URL(request.url()).pathname.startsWith('/api/'))
      apiRequests.push(request.url())
  })
  await page.goto('/?weekStart=2026-12-07')
  await expect(page.getByRole('heading', { name: 'ตารางชีวิต' })).toBeVisible()
  await expect(
    page.getByRole('navigation', { name: 'เปลี่ยนสัปดาห์' }),
  ).toHaveCount(0)
  await expect(
    page.getByRole('button', { name: 'เพิ่มแผน', exact: true }),
  ).toBeVisible()
  await expect(page.locator('.board-heading .day-heading')).toHaveText([
    'วันจันทร์',
    'วันอังคาร',
    'วันพุธ',
    'วันพฤหัสบดี',
    'วันศุกร์',
    'วันเสาร์',
    'วันอาทิตย์',
  ])
  await expect(page.locator('.day-column:visible')).toHaveCount(
    isMobile ? 1 : 7,
  )
  await expect(
    page.locator('.day-column:visible').getByText('ทำงาน', { exact: true }),
  ).toHaveCount(isMobile ? 1 : 5)
  expect(
    await page
      .locator('.board-scroll')
      .evaluate((element) => element.scrollTop),
  ).toBeGreaterThan(0)
  expect(apiRequests).toEqual([])
})

test('saves repeat days and keeps edit and delete history across reloads', async ({
  page,
  isMobile,
}) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'เพิ่มแผน', exact: true }).click()
  const dialog = page.getByRole('dialog')
  const title = dialog.getByLabel('ชื่อแผน')
  await expect(title).toBeFocused()
  await title.fill('อ่านหนังสือทดสอบ')
  await dialog.getByLabel('หมวดหมู่').selectOption({ label: 'การเรียนรู้' })
  await expect(dialog.getByLabel('วันจันทร์', { exact: true })).toBeChecked()
  await dialog.getByLabel('วันอาทิตย์', { exact: true }).check()
  await dialog.getByLabel('เวลาเริ่ม').fill('07:00')
  await dialog.getByLabel('เวลาจบ').fill('06:00')
  await dialog.getByRole('button', { name: 'บันทึกแผน' }).click()
  await expect(dialog.getByRole('alert')).toContainText('ระบุเวลาจบหลังเวลาเริ่ม')
  await dialog.getByLabel('เวลาจบ').fill('08:00')
  await dialog.getByRole('button', { name: 'บันทึกแผน' }).click()
  await expect(dialog).toBeHidden()

  await page.reload()
  const visibleCards = page.getByRole('button', { name: /^อ่านหนังสือทดสอบ/ })
  await expect(visibleCards).toHaveCount(isMobile ? 1 : 2)
  await visibleCards.first().click()
  await expect(dialog.getByLabel('วันอาทิตย์', { exact: true })).toBeChecked()
  await title.fill('อ่านหนังสือฉบับแก้ไข')
  await dialog.getByRole('button', { name: 'บันทึกแผน' }).click()
  const updatedCards = page.getByRole('button', { name: /^อ่านหนังสือฉบับแก้ไข/ })
  await updatedCards.first().click()
  await dialog.getByRole('button', { name: 'ดูประวัติ', exact: true }).click()
  await expect(dialog.getByText('ฉบับ 2 · แก้ไขแผน')).toBeVisible()
  await expect(dialog.getByText('อ่านหนังสือทดสอบ · การเรียนรู้')).toBeVisible()
  await dialog.getByRole('button', { name: 'ย้อนกลับ' }).click()
  await dialog.getByRole('button', { name: 'ลบแผน', exact: true }).click()
  await expect(
    dialog.getByText('ลบแผน “อ่านหนังสือฉบับแก้ไข” จากทุกวันที่เลือกหรือไม่'),
  ).toBeVisible()
  await dialog.getByRole('button', { name: 'ยืนยันลบแผน' }).click()
  await expect(updatedCards).toHaveCount(0)

  await page.reload()
  await expect(updatedCards).toHaveCount(0)
  await page.getByRole('button', { name: /^แผนที่ลบแล้ว/ }).click()
  await dialog.getByRole('button', { name: 'อ่านหนังสือฉบับแก้ไข' }).click()
  await expect(dialog.getByRole('listitem')).toHaveCount(3)
  await expect(dialog.getByText('ฉบับ 3 · ลบแผน')).toBeVisible()
})

test('shows different weekday activities and carries overnight sleep into Monday', async ({
  page,
  isMobile,
}) => {
  await page.goto('/')
  const monday = page.locator('.day-column:visible').first()
  await expect(monday.getByText('00:00–05:00')).toHaveCount(1)
  await expect(monday.getByText('ทำงาน', { exact: true })).toHaveCount(1)

  if (isMobile) {
    await page.getByRole('button', { name: 'วันอาทิตย์', exact: true }).click()
    await expect(page.locator('.day-heading:visible')).toHaveText('วันอาทิตย์')
  }
  const sunday = page.locator('.day-column:visible').last()
  await expect(sunday.getByText('ทำงาน', { exact: true })).toHaveCount(0)
  await expect(sunday.getByText('23:00–24:00')).toHaveCount(1)
})
