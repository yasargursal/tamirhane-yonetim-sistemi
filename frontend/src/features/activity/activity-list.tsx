import { Link } from '@tanstack/react-router'
import { ArrowRight } from 'lucide-react'
import { formatDateTime, formatPlate } from '@/lib/format'
import { type AuditEntry } from '@/lib/types'
import { changeLines, describe, type ChangeLine } from './describe'

export function ActivityList({ entries }: { entries: AuditEntry[] }) {
  return (
    <ul className='divide-y rounded-xl border bg-card px-4 shadow-xs sm:px-5'>
      {entries.map((entry) => {
        const lines = changeLines(entry)
        return (
          <li key={entry.id} className='space-y-1 py-4'>
            <div className='flex flex-wrap items-baseline justify-between gap-x-4'>
              <h2 className='font-semibold'>{describe(entry)}</h2>
              <p className='text-sm text-muted-foreground'>
                {formatDateTime(entry.createdAt)}, {entry.userName}
              </p>
            </div>
            <SubjectLink entry={entry} />
            {lines.length > 0 && (
              <dl className='space-y-1 text-sm'>
                {lines.map((line) => (
                  <div key={line.field} className='flex flex-wrap gap-x-2'>
                    <dt className='text-muted-foreground'>{line.label}:</dt>
                    <dd className='min-w-0 break-words whitespace-pre-line'>
                      <Value line={line} updated={entry.action === 'updated'} />
                    </dd>
                  </div>
                ))}
              </dl>
            )}
          </li>
        )
      })}
    </ul>
  )
}

function Value({ line, updated }: { line: ChangeLine; updated: boolean }) {
  if (!updated) return line.new ?? line.old
  return (
    <>
      <span className='text-muted-foreground'>{line.old ?? 'boş'}</span>
      <ArrowRight
        className='mx-1.5 inline size-3.5 text-muted-foreground'
        aria-label='yeni değer'
      />
      <span className='font-medium'>{line.new ?? 'boş'}</span>
    </>
  )
}

const linkClass =
  '-my-1 inline-flex min-h-11 items-center font-medium break-words text-primary underline underline-offset-4'

/** İşlemin yapıldığı kayda götürür. */
function SubjectLink({ entry }: { entry: AuditEntry }) {
  const { entity, subject, subjectId: id } = entry
  switch (entity) {
    case 'customer':
      return (
        <Link to='/customers/$id' params={{ id }} className={linkClass}>
          {subject}
        </Link>
      )
    case 'account_transaction':
      return (
        <Link
          to='/accounts/$customerId'
          params={{ customerId: id }}
          className={linkClass}
        >
          {subject}
        </Link>
      )
    case 'vehicle':
    case 'appointment':
      return (
        <Link
          to='/vehicles/$plate'
          params={{ plate: subject }}
          className={linkClass}
        >
          {formatPlate(subject)}
        </Link>
      )
    case 'work_order':
    case 'work_order_item':
      return (
        <Link to='/work-orders/$id' params={{ id }} className={linkClass}>
          İş emri {subject}
        </Link>
      )
    case 'purchase_order':
      return (
        <Link to='/purchase-orders/$id' params={{ id }} className={linkClass}>
          Sipariş {subject}
        </Link>
      )
    case 'supplier':
    case 'supplier_transaction':
      return (
        <Link to='/suppliers/$id' params={{ id }} className={linkClass}>
          {subject}
        </Link>
      )
    case 'part':
    case 'stock_movement':
      return (
        <Link to='/parts/$id' params={{ id }} className={linkClass}>
          {subject}
        </Link>
      )
    default:
      return <p className='font-medium break-words'>{subject}</p>
  }
}
