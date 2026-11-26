import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'
import axiosInstance from '../api/axiosInstance'
import toast from 'react-hot-toast'
import Navbar from '../components/Navbar'
import '../styles/AdminReviews.css'

function Pagination({ page, total, setPage }) {
  const pages = Math.ceil(total / 5)
  if (pages <= 1) return null

  return (
    <div className="pagination-bar">
      <button disabled={page === 1} onClick={() => setPage(page - 1)}>«</button>

      {page > 2 && <button onClick={() => setPage(1)}>1</button>}
      {page > 3 && <span>...</span>}

      {page > 1 && <button onClick={() => setPage(page - 1)}>{page - 1}</button>}
      <button className="pagination-active">{page}</button>
      {page < pages && <button onClick={() => setPage(page + 1)}>{page + 1}</button>}

      {page < pages - 2 && <span>...</span>}
      {page < pages - 1 && <button onClick={() => setPage(pages)}>{pages}</button>}

      <button disabled={page === pages} onClick={() => setPage(page + 1)}>»</button>
    </div>
  )
}

export default function AdminReviews() {

  const { t } = useTranslation()

  const [searchParams, setSearchParams] = useSearchParams()
  const reviewId = searchParams.get('reviewId')

  const [reviews, setReviews] = useState([])
  const [products, setProducts] = useState([])
  const [rating, setRating] = useState('')
  const [productId, setProductId] = useState('')
  const [page, setPage] = useState(1)
  const [total, setTotal] = useState(0)
  const [stats, setStats] = useState(null)
  const [productAverage, setProductAverage] = useState(null)
  const [sortBy, setSortBy] = useState('latest')
  const [userId, setUserId] = useState('')
  const [users, setUsers] = useState([])
  const [hiddenCount, setHiddenCount] = useState(0)
  const [selected, setSelected] = useState(null)
  const [status, setStatus] = useState('')

  const [showHidden, setShowHidden] = useState(false)
  const [hiddenReviews, setHiddenReviews] = useState([])
  const [hiddenPage, setHiddenPage] = useState(1)
  const [hiddenTotal, setHiddenTotal] = useState(0)

  const [pending, setPending] = useState([])
  const [pendingPage, setPendingPage] = useState(1)
  const [pendingTotal, setPendingTotal] = useState(0)
  const [showPending, setShowPending] = useState(true)

  const lowRatedCount = (stats?.stars ?? [])
    .filter((s) => s.rating <= 2)
    .reduce((sum, s) => sum + s.count, 0)

  const load = async () => {
    try {
      const res = await axiosInstance.get('/reviews/admin', {
        params: {
          rating: rating || undefined,
          productId: productId || undefined,
          userId: userId || undefined,
          status: status,
          sortBy,
          page,
          reviewId: reviewId || undefined,
        },
      })

      setReviews(res.data.items)
      setTotal(res.data.total)
      setProductAverage(res.data.productAverage)
      setUsers(res.data.users)

      if (res.data.items.length === 0 && page > 1)
        setPage(page - 1)

    } catch (error) {
      toast.error(t('Failed to load reviews'))
    }
  }

  const loadDashboard = async () => {
    try {
      const summaryRes = await axiosInstance.get('/reviews/admin/summary')

      setStats(summaryRes.data.stats)
      setProducts(summaryRes.data.products)
      setHiddenCount(summaryRes.data.stats.hidden)
    } catch (error) {
      console.error('Failed to load dashboard:', error)
    }
  }

  const act = async (request, message) => {
    try {
      await request()
      toast.success(message)
      refreshAll()
      window.dispatchEvent(new Event('notifications-changed'))// when a review status is updated we send an event for the icon to reloads its count
    } catch {
      toast.error('Action failed')
    }
  }

  const toggleHide = (id) => act(() => axiosInstance.post(`/reviews/${id}/toggle-hide`), 'Review updated')

  const updateStatus = (id, s) => act(() => axiosInstance.put(`/reviews/admin/${id}/status`, null, { params: { status: s } }), `Review ${s.toLowerCase()}`)

  const remove = (id) => window.confirm('Delete this review permanently?') && act(() => axiosInstance.delete(`/reviews/admin/${id}`), 'Review deleted')

  const loadHiddenReviews = async () => {
    try {
      const res = await axiosInstance.get('/reviews/admin', {
        params: { hiddenOnly: true, page: hiddenPage }
      })
      setHiddenReviews(res.data.items)
      setHiddenTotal(res.data.total)
      if (res.data.items.length === 0 && hiddenPage > 1)
        setHiddenPage(hiddenPage - 1)
    } catch {
      toast.error(t('Failed to load hidden reviews'))
    }
  }

  const loadPending = async () => {
    try {
      const res = await axiosInstance.get('/reviews/admin', {
        params: { status: 'Pending', page: pendingPage }
      })
      setPending(res.data.items)
      setPendingTotal(res.data.total)

      // last item on this page was approved -> go back one page
      if (res.data.items.length === 0 && pendingPage > 1) setPendingPage(p => p - 1)
    } catch {
      toast.error('Failed to load pending reviews')
    }
  }

  const refreshAll = () => {
    load()
    loadDashboard()
    loadPending()
    if (showHidden) loadHiddenReviews()
  }

  const buttons = (r) => {// r contains the complete review object (one review row data)
    // this checks for each review row when the map runs
    if (r.status === 'Pending')
      return (
        <>
          <button className="approve-btn" onClick={() => updateStatus(r.id, 'Approved')}>Approve</button>
          <button className="reject-btn" onClick={() => updateStatus(r.id, 'Rejected')}>Reject</button>
        </>
      )

    if (r.status === 'Rejected')
      return (
        <button className="approve-btn" onClick={() => updateStatus(r.id, 'Approved')}>Approve</button>
      )

    // if the review is neither Pending nor Rejected, it reaches the last return
    return (
      <>
        <button className={r.isHidden ? 'show-btn' : 'hide-btn'} onClick={() => toggleHide(r.id)}>{r.isHidden ? t('show') : t('hide')}</button>
        <button className="delete-review-btn" onClick={() => remove(r.id)}>{t('delete')}</button>
      </>
    )
  }

  const filter = (value, setValue, options) => (// value is productId, setValue is setProductId, when a filter value is changed, the page is reset to 1
    <select value={value} onChange={(e) => { setValue(e.target.value); setPage(1) }}>
      {options.map(([v, label]) => <option key={v} value={v}>{label}</option>)}
    </select>
  )

  const section = (cls, title, rows, total, page, setPage, onClose) => (
    <div className={cls}>
      <div className="section-header">
        <h3>{title} ({total})</h3>
        <button className="modal-close" onClick={onClose}>×</button>
      </div>

      <div className="table-container">
        <table className="product-table">
          <thead>
            <tr>
              <th>{t('product')}</th>
              <th>{t('user')}</th>
              <th>{t('rating')}</th>
              <th className="comment-column">{t('comment')}</th>
              <th>{t('actions')}</th>
            </tr>
          </thead>
          <tbody>
            {rows.map(r => (
              <tr key={r.id} onClick={() => setSelected(r)}>
                <td>{r.productName}</td>
                <td>{r.userName}</td>
                <td><span className="rating-pill">★ {r.rating}</span></td>
                <td className="comment-column"><div className="comment-text">{r.comment || '—'}</div></td>
                <td><div className="review-actions" onClick={(e) => e.stopPropagation()}>{buttons(r)}</div></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <Pagination page={page} total={total} setPage={setPage} />
    </div>
  )

  useEffect(() => { load() }, [rating, productId, userId, status, sortBy, page, reviewId])

  useEffect(() => { loadPending() }, [pendingPage])

  useEffect(() => {
    if (showHidden) loadHiddenReviews()
  }, [showHidden, hiddenPage])

  useEffect(() => { loadDashboard() }, [])

  useEffect(() => {
    const refresh = () => {
      refreshAll()
      setShowPending(true)
    }

    window.addEventListener('new-review', refresh)
    return () => window.removeEventListener('new-review', refresh)
  }, [rating, productId, userId, status, sortBy, page, pendingPage, showHidden, hiddenPage, reviewId])

  return (
    <div>
      <Navbar />

      <div className="home-page">

        {stats && !reviewId && (
          <section className="review-dashboard">

            <div className="dashboard-heading">
              <div>
                <h2>{t('reviewOverview')}</h2>
                <p>{t('reviewDescription')}</p>
              </div>
            </div>

            <div className="review-stat-grid">

              <div className="review-stat-card">
                <p>{t('totalReviews')}</p>
                <h3>{stats.total}</h3>
                <span>{t('allCustomerReviews')}</span>
              </div>

              <div className="review-stat-card pending-card" onClick={() => setShowPending(s => !s)}>
                <p>Pending Reviews</p>
                <h3>{pendingTotal}</h3>
                <span>{pendingTotal > 0 ? 'Click to approve or reject' : 'All caught up'}</span>
              </div>

              <div className="review-stat-card hidden-review-card" onClick={() => { setHiddenPage(1); setShowHidden(s => !s) }}>
                <p>{t('hiddenReviews')}</p>
                <h3>{hiddenCount}</h3>
                <span>{t('clickToViewHidden')}</span>
              </div>

              <div className="review-stat-card">
                <p>{t('lowRatedReviews')}</p>
                <h3>{lowRatedCount}</h3>
                <span>{t('oneToTwoStars')}</span>
              </div>

            </div>

            {showPending && !reviewId && pendingTotal > 0 && section('pending-section', 'Pending reviews', pending, pendingTotal, pendingPage, setPendingPage, () => setShowPending(false))}

            {showHidden && hiddenTotal > 0 && section('hidden-section', 'Hidden reviews', hiddenReviews, hiddenTotal, hiddenPage, setHiddenPage, () => setShowHidden(false))}

            <div className="rating-distribution">
              <div className="rating-summary">
                <h3>{Number(stats.average).toFixed(1)}</h3>
                <div className="rating-summary-stars">
                  {[1, 2, 3, 4, 5].map((n) => (
                    <span key={n} className={n <= Math.round(stats.average) ? 'filled' : ''}>★</span>
                  ))}
                </div>
                <p>{t('basedOnReviews', { count: stats.approved })}</p>
              </div>

              <div className="rating-bars">
                {[5, 4, 3, 2, 1].map((star) => {
                  const count = stats.stars.find(s => s.rating === star)?.count ?? 0
                  const percentage = stats.approved > 0 ? (count / stats.approved) * 100 : 0

                  return (
                    <div className="rating-row" key={star}>
                      <span className="rating-label">{star} {t('star')}</span>
                      <div className="rating-track">
                        <div className="rating-fill" style={{ width: `${percentage}%` }} />
                      </div>
                      <span className="rating-percent">{Math.round(percentage)}%</span>
                      <span className="rating-count">({count})</span>
                    </div>
                  )
                })}
              </div>
            </div>

          </section>
        )}

        <div className="reviews-panel">
          <h2>{reviewId ? 'Review details' : t('allReviews', { count: total })}</h2>

          {reviewId && (// clicking back to all reviews removes the query parameter from the URL.
            <button className="back-to-all-reviews" onClick={() => setSearchParams({})}>← Back to all reviews</button>
          )}

          {!reviewId && (
            <div className="admin-filters">
              {filter(productId, setProductId, [['', t('allProducts')], ...products.map((p) => [p.productId, p.name])])}
              {filter(userId, setUserId, [['', t('allUsers')], ...users.map((u) => [u.userId, u.userName])])}
              {filter(rating, setRating, [['', t('allRatings')], ...[5, 4, 3, 2, 1].map((n) => [n, `${n} stars`])])}
              {filter(sortBy, setSortBy, [['latest', t('latest')], ['highest', t('highestRated')]])}
              {filter(status, setStatus, [['', 'All status'], ['Pending', 'Pending'], ['Approved', 'Approved'], ['Rejected', 'Rejected']])}
            </div>
          )}

          {productId && productAverage != null && (<p>{t('averageRating')}: ⭐ {productAverage.toFixed(1)} / 5</p>)}

          <div className="table-container">
            <table className="product-table">
              <thead>
                <tr>
                  <th>{t('product')}</th>
                  <th>{t('user')}</th>
                  <th>{t('rating')}</th>
                  <th className="comment-column">{t('comment')}</th>
                  <th>{t('status')}</th>
                  <th>{t('actions')}</th>
                </tr>
              </thead>

              <tbody>
                {reviews.map((r) => {

                  return (

                    <tr key={r.id} className={r.isHidden ? 'row-hidden' : ''} onClick={() => setSelected(r)}>
                      <td>{r.productName}</td>
                      <td>{r.userName}</td>
                      <td className="review-stars">⭐ {r.rating}</td>

                      <td className="comment-column">
                        <div className="comment-text">{r.comment || '—'}</div>
                      </td>

                      <td><span className={`review-status ${r.status.toLowerCase()}`}>{r.status}</span>
                        {r.isHidden && <span className="review-status hidden-tag">Hidden</span>}
                      </td>

                      <td>
                        <div className="review-actions" onClick={(e) => e.stopPropagation()}>
                          {r.status === 'Pending' && !reviewId ? <span className="hint-text">Waiting for approval</span> : buttons(r)}
                        </div>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>

          <Pagination page={page} total={total} setPage={setPage} />

          {reviews.length === 0 && (
            <p className="hint-text">{t('noReviewsYet')}</p>
          )}
        </div>
      </div>

      {selected && (
        <div className="modal-overlay" onClick={() => setSelected(null)}>
          <div className="review-modal" onClick={(e) => e.stopPropagation()}>
            <div className="modal-header">
              <h3>{t('reviewDetails')}</h3>
              <button className="modal-close" onClick={() => setSelected(null)}>×</button>
            </div>

            <div className="modal-row"><span>{t('product')}</span><p>{selected.productName}</p></div>
            <div className="modal-row"><span>{t('user')}</span><p>{selected.userName}</p></div>
            <div className="modal-row"><span>{t('rating')}</span><p className="review-stars">⭐ {selected.rating}</p></div>
            <div className="modal-row"><span>{t('status')}</span><p>{selected.status}{selected.isHidden && ' (Hidden)'}</p></div>
            <div className="modal-row"><span>{t('comment')}</span><p className="modal-comment">{selected.comment || 'No comment'}</p></div>
            <div className="review-actions" onClick={() => setSelected(null)}>{buttons(selected)}</div>
          </div>

        </div>
      )}
    </div>
  )
}