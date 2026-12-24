import { type ServiceReminder } from '@/lib/types'

/** Haber verilmemiş ve randevusu da olmayan araç. */
export const needsNotice = (reminder: ServiceReminder) =>
  !reminder.remindedOn && !reminder.appointmentOn
