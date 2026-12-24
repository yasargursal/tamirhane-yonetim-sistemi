import { formatDate, formatNumber, today } from './format'
import { type ServiceReminder } from './types'

export type ServicePlan = Pick<
  ServiceReminder,
  'nextServiceOn' | 'nextServiceKm'
>

/** "24 Haziran 2027 veya 130.000 km" */
export const formatService = ({ nextServiceOn, nextServiceKm }: ServicePlan) =>
  [
    formatDate(nextServiceOn),
    nextServiceKm !== null && `${formatNumber(nextServiceKm)} km`,
  ]
    .filter(Boolean)
    .join(' veya ')

export const isKmReached = (plan: ServicePlan, odometerKm: number | null) =>
  plan.nextServiceKm !== null &&
  odometerKm !== null &&
  odometerKm >= plan.nextServiceKm

/** Tarihi geldi veya aracın son gelişinde kilometresi dolmuştu. */
export const isServiceDue = (
  plan: ServicePlan & { lastOdometerKm: number | null }
) => plan.nextServiceOn <= today() || isKmReached(plan, plan.lastOdometerKm)
