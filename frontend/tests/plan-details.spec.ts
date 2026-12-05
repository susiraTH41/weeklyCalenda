import { expect, test } from '@playwright/test'

test('shares activity details across repeat days and keeps the previous text in history', async ({
  page,
  isMobile,
}) => {
  const original = 'เตรียมเอกสาร\nตรวจรายการงาน'
  const updated = 'ส่งสรุปให้ทีม'
  const monday = page.getByRole('button', { name: /^ทำงาน · วันจันทร์ / })
  const tuesday = page.getByRole('button', { name: /^ทำงาน · วันอังคาร / })
  const detail = page.getByRole('textbox', { name: /^รายละเอียด/ })
  const save = page.getByRole('button', { name: 'บันทึกแผน', exact: true })
  const dialog = page.getByRole('dialog')

  await page.goto('/')
  await monday.click()
  await detail.fill(original)
  await save.click()
  await expect(dialog).toBeHidden()
  await expect(monday).toHaveAttribute('title', /เตรียมเอกสาร/)

  await page.reload()
  if (isMobile)
    await page.getByRole('button', { name: 'วันอังคาร', exact: true }).click()
  await expect(tuesday).toHaveAttribute('title', /ตรวจรายการงาน/)
  await tuesday.click()
  await expect(detail).toHaveValue(original)
  await detail.fill(updated)
  await save.click()
  await expect(dialog).toBeHidden()
  await tuesday.click()
  await expect(detail).toHaveValue(updated)
  await page.getByRole('button', { name: 'ดูประวัติ' }).click()
  const history = dialog.getByRole('listitem')
  await expect(history.first()).toContainText(updated)
  await expect(history.nth(1)).toContainText('เตรียมเอกสาร')

  await page.getByRole('button', { name: 'ย้อนกลับ' }).click()
  await detail.fill('')
  await save.click()
  await expect(dialog).toBeHidden()
  await tuesday.click()
  await expect(detail).toHaveValue('')
})
