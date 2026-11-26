import { useNavigate, Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import toast from 'react-hot-toast'
import { useAuth } from '../context/AuthContext'
import NotificationBell from './NotificationBell'
import "../styles/NavBar.css"

export default function Navbar() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const { t, i18n } = useTranslation()

  const isAdmin = user?.role === 'Admin'

  function handleLanguageChange(e) {
    const language = e.target.value

    i18n.changeLanguage(language)
    localStorage.setItem('language', language)
  }

  function handleLogout() {
    logout()
    toast.success('Logged out successfully')
    navigate('/login')
  }

  return (
    <nav className="navbar">

      <Link to={isAdmin ? '/admin-home' : '/user-home'} className="brand">Ecommerce App</Link>

      <div className="navbar-right">

        {isAdmin ? (
          <>
            <Link to="/admin-home" className="nav-link">{t('adminDashboard')}</Link>
            <Link to="/admin/products" className="nav-link">{t('manageProducts')}</Link>
            <Link to="/admin/orders" className="nav-link">{t('manageOrders')}</Link>
            <Link to="/admin/reviews" className="nav-link">{t('manageReviews')}</Link>
            <NotificationBell />
          </>
        ) : (
          <>
            <Link to="/user-home" className="nav-link">{t('home')}</Link>
            <Link to="/products" className="nav-link">{t('products')}</Link>

            {user && (
              <>
                <Link to="/cart" className="nav-link">{t('cart')}</Link>
                <Link to="/orders" className="nav-link">{t('myOrders')}</Link>
              </>
            )}
          </>
        )}

        {user ? (
          <>
            <span className="role-badge">{user.role}</span>
            <button onClick={handleLogout}>{t('logout')}</button>
          </>
        ) : (
          <>
            <Link to="/login" className="nav-link">{t('login')}</Link>
            <Link to="/register" className="nav-link">{t('register')}</Link>
          </>
        )}

        <select className="language-select" value={i18n.language} onChange={handleLanguageChange}aria-label="Select language">
          <option value="en">English</option>
          <option value="kn">ಕನ್ನಡ</option>
          <option value="hi">हिन्दी</option>
        </select>

      </div>
    </nav>
  )
}
