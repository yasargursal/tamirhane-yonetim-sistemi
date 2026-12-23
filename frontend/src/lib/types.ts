// API yanıtlarının karşılıkları (backend/src/Api içindeki ...Response kayıtları)

export type UserRole = 'owner' | 'cashier' | 'mechanic'
export type WorkOrderStatus =
  'waiting' | 'in_progress' | 'ready' | 'delivered' | 'cancelled'

export type Me = {
  id: string
  fullName: string
  username: string
  role: UserRole
  shopName: string
}

export type WorkOrderSummary = {
  id: string
  number: number
  status: WorkOrderStatus
  plate: string
  customerName: string
  complaint: string
  createdAt: string
}

export type WorkOrder = WorkOrderSummary & {
  vehicleId: string
  customerId: string
  assignedUserId: string | null
  assignedUserName: string | null
  odometerKm: number | null
  deliveredAt: string | null
  items: {
    id: string
    type: 'part' | 'labor'
    description: string
    quantity: number
    unitPrice: number
    total: number
  }[]
  total: number
}

export type VehicleHistory = {
  vehicle: {
    id: string
    customerId: string
    plate: string
    brand: string | null
    model: string | null
    year: number | null
  }
  customer: {
    id: string
    fullName: string
    phone: string | null
    note: string | null
  }
  workOrders: WorkOrder[]
}
