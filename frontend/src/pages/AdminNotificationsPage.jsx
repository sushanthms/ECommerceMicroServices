import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import toast from 'react-hot-toast'
import axiosInstance from '../api/axiosInstance'
import Navbar from '../components/Navbar'
import '../styles/AdminNotifications.css'

// the server sends UTC times without a "Z", so add it before showing local time
const showTime = (t) => new Date(t.endsWith('Z') ? t : t + 'Z').toLocaleString()

export default function AdminNotificationsPage() {
    const navigate = useNavigate()
    const [items, setItems] = useState([])
    const [unreadCount, setUnreadCount] = useState(0)
    const [unreadOnly, setUnreadOnly] = useState(false)

    const load = async () => {
        try {
            const res = await axiosInstance.get('/reviews/notifications', { params: { unreadOnly } })
            setItems(res.data.items)
            setUnreadCount(res.data.unreadCount)
        } catch {
            toast.error('Failed to load notifications')
        }
    }

    const changed = () => {
        load()
        window.dispatchEvent(new Event('notifications-changed'))
    }

    const markRead = async (id) => {
        await axiosInstance.post(`/reviews/notifications/${id}/read`)
        changed()
    }

    const markAllRead = async () => {
        await axiosInstance.post('/reviews/notifications/read-all')
        changed()
    }

    useEffect(() => { load() }, [unreadOnly])

    useEffect(() => {
        window.addEventListener('new-review', load)
        return () => window.removeEventListener('new-review', load)
    }, [unreadOnly])

    return (
        <div>
            <Navbar />
            <div className="home-page">
                <div className="notif-page">
                    <h2>Notifications ({unreadCount} unread)</h2>

                    <div className="notif-toolbar">
                        <button className="notif-btn" onClick={() => setUnreadOnly(false)} disabled={!unreadOnly}>All</button>
                        <button className="notif-btn" onClick={() => setUnreadOnly(true)} disabled={unreadOnly}>Unread</button>
                        <button className="notif-btn" onClick={markAllRead} disabled={unreadCount === 0}>Mark all as read</button>
                    </div>

                    {items.length === 0 && <p>No notifications.</p>}

                    {items.map((n) => (
                        <div key={n.id} className={`notif-card ${n.isRead ? '' : 'unread'}`}>
                            <div>
                                <strong>{n.type === 'New' ? 'New review' : 'Review edited'}</strong>
                                {' '}· ⭐ {n.rating} on {n.productName} by {n.userName}
                                <div className="notif-time">{showTime(n.createdAt)}</div>
                            </div>

                            <div className="notif-actions">
                                <button className="notif-btn" onClick={async () => {
                                    if (!n.isRead) {
                                        await markRead(n.id)
                                    }
                                    navigate(`/admin/reviews?reviewId=${n.reviewId}`)
                                }}
                                >View review
                                </button>
                                
                                {!n.isRead && (<button className="notif-btn" onClick={() => markRead(n.id)}>Mark as read</button>)}
                            </div>
                        </div>
                    ))}
                </div>
            </div>
        </div>
    )
}