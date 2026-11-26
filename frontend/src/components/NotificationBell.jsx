import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import axiosInstance from '../api/axiosInstance'
import '../styles/AdminNotifications.css'

export default function NotificationBell() {
  const [count, setCount] = useState(0)

  const load = () =>
    axiosInstance
      .get('/reviews/notifications', { params: { unreadOnly: true } })
      .then((res) => setCount(res.data.unreadCount))
      .catch(() => {})

  useEffect(() => {
    load()
    window.addEventListener('new-review', load)// a user just submitted or edited
    window.addEventListener('notifications-changed', load)// the admin marked something read
    return () => {
      window.removeEventListener('new-review', load)
      window.removeEventListener('notifications-changed', load)
    }
  }, [])

 return (
  <Link to="/admin/notifications" className="notif-bell">🔔{count > 0 && <span className="notif-badge">{count}</span>}
  </Link>
)
}