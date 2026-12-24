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
  shopPhone: string | null
}

export type WorkOrderSummary = {
  id: string
  number: number
  status: WorkOrderStatus
  plate: string
  customerName: string
  complaint: string
  createdAt: string
  /** Yalnızca gün: 2026-12-25 */
  estimatedDeliveryOn: string | null
  total: number
}

export type WorkOrder = WorkOrderSummary & {
  vehicleId: string
  vehicleBrand: string | null
  vehicleModel: string | null
  vehicleYear: number | null
  nextServiceOn: string | null
  nextServiceKm: number | null
  customerId: string
  customerPhone: string | null
  diagnosis: string | null
  assignedUserId: string | null
  assignedUserName: string | null
  odometerKm: number | null
  previousOdometerKm: number | null
  deliveredAt: string | null
  items: {
    id: string
    type: 'part' | 'labor'
    description: string
    quantity: number
    unitPrice: number
    total: number
  }[]
}

export type Appointment = {
  id: string
  /** Yalnızca gün: 2026-12-25 */
  scheduledOn: string
  /** Dükkanın saati: 10:30:00 */
  scheduledTime: string
  status: 'expected' | 'arrived' | 'cancelled'
  complaint: string
  cancelReason: string | null
  workOrderId: string | null
  vehicleId: string
  plate: string
  brand: string | null
  model: string | null
  customerId: string
  customerName: string
  customerPhone: string | null
}

export type ServiceReminder = {
  vehicleId: string
  plate: string
  brand: string | null
  model: string | null
  customerName: string
  customerPhone: string | null
  nextServiceOn: string
  nextServiceKm: number | null
  lastOdometerKm: number | null
  /** Müşteriye haber verildiği işaretlenen gün */
  remindedOn: string | null
  appointmentOn: string | null
}

export type StatusChange = {
  id: string
  newStatus: WorkOrderStatus
  userName: string
  createdAt: string
}

export type VehicleHistory = {
  vehicle: {
    id: string
    customerId: string
    plate: string
    brand: string | null
    model: string | null
    year: number | null
    /** Sonraki bakımın günü: 2027-06-24 */
    nextServiceOn: string | null
    nextServiceKm: number | null
    serviceRemindedOn: string | null
  }
  customer: {
    id: string
    fullName: string
    phone: string | null
    note: string | null
  }
  workOrders: WorkOrder[]
}

export type Customer = VehicleHistory['customer']

export type CustomerDetail = Customer & {
  vehicles: Pick<
    VehicleHistory['vehicle'],
    'id' | 'plate' | 'brand' | 'model' | 'year'
  >[]
  workOrders: WorkOrderSummary[]
}

export type Part = {
  id: string
  name: string
  code: string | null
  unit: string
  quantityOnHand: number
  minQuantity: number
  salePrice: number
  isActive: boolean
  isLow: boolean
}

export type Assignee = { id: string; fullName: string; role: UserRole }
export type PaymentMethod = 'cash' | 'card' | 'transfer'

export type StockMovement = {
  id: string
  quantityChange: number
  reason:
    | 'purchase'
    | 'work_order'
    | 'return'
    | 'correction'
    | 'purchase_cancellation'
  workOrderNumber: number | null
  supplierName: string | null
  userName: string
  note: string | null
  createdAt: string
}

export type Supplier = {
  id: string
  name: string
  contactName: string | null
  phone: string | null
  note: string | null
  isActive: boolean
}

export type SupplierPurchase = {
  id: string
  partId: string
  partName: string
  unit: string
  quantity: number
  /** Alış fiyatı yazılmadıysa ikisi de boştur. */
  unitCost: number | null
  total: number | null
  userName: string
  note: string | null
  createdAt: string
  isCancelled: boolean
}

export type PurchaseNeed = {
  partId: string
  partName: string
  code: string | null
  unit: string
  quantityOnHand: number
  minQuantity: number
  /** Açık siparişlerde beklenen miktar */
  onOrder: number
  suggestedQuantity: number
  /** Parçanın en son alındığı tedarikçi */
  supplierId: string | null
  supplierName: string | null
}

export type PurchaseOrderStatus = 'open' | 'received' | 'cancelled'
export type PurchaseOrderSummary = {
  id: string
  number: number
  status: PurchaseOrderStatus
  supplierName: string
  itemCount: number
  createdAt: string
}
export type PurchaseOrder = {
  id: string
  number: number
  status: PurchaseOrderStatus
  supplier: Supplier
  note: string | null
  userName: string
  createdAt: string
  items: {
    id: string
    partId: string
    partName: string
    code: string | null
    unit: string
    quantity: number
    receivedQuantity: number | null
    isCancelled: boolean
  }[]
}

export type SupplierBalance = { supplierId: string; balance: number }
export type SupplierTransaction = {
  id: string
  type: 'purchase' | 'payment' | 'correction' | 'cancellation'
  amount: number
  paymentMethod: PaymentMethod | null
  /** Alımla birlikte yazılan borç ve ödemede dolu */
  partName: string | null
  userName: string
  note: string | null
  createdAt: string
  isCancelled: boolean
}
/** Bakiye artıysa dükkan tedarikçiye borçludur. */
export type SupplierAccount = SupplierBalance & {
  transactions: SupplierTransaction[]
}

export type Debtor = {
  customerId: string
  fullName: string
  phone: string | null
  balance: number
}

export type AccountTransaction = {
  id: string
  type: 'charge' | 'payment' | 'correction' | 'cancellation'
  amount: number
  paymentMethod: PaymentMethod | null
  workOrderNumber: number | null
  userName: string
  note: string | null
  createdAt: string
  isCancelled: boolean
}

export type Account = Debtor & { transactions: AccountTransaction[] }

export type CollectionTotals = Record<PaymentMethod | 'total', number>
export type Collections = {
  today: CollectionTotals
  month: CollectionTotals
}

/** Alış fiyatı bilinmeyen parçalar toplam kâra katılmaz, satış tutarları ayrı gelir. */
export type ProfitTotals = {
  partSales: number
  partCost: number
  labor: number
  unknownCostSales: number
  total: number
}
export type Profit = { today: ProfitTotals; month: ProfitTotals }

export type AuditValue = string | number | boolean | null
export type AuditEntry = {
  id: string
  action: 'created' | 'updated' | 'removed'
  /** Değişen tablo: work_order_item gibi */
  entity: string
  /** Gidilecek kayıt: iş emri satırında iş emri, ödemede müşteri */
  subjectId: string
  subject: string
  changes: { field: string; old: AuditValue; new: AuditValue }[]
  userName: string
  createdAt: string
}

export type User = {
  id: string
  fullName: string
  username: string
  role: UserRole
  isActive: boolean
}
