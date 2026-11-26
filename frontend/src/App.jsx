import { Routes, Route, Navigate } from 'react-router-dom'
import { Toaster } from 'react-hot-toast'
import Login from './pages/Login'
import Register from './pages/Register'
import UserHome from './pages/UserHome'
import AdminHome from './pages/AdminHome'
import Products from './pages/Products'
import Cart from './pages/Cart'
import ProtectedRoute from './components/ProtectedRoute'
import Checkout from './pages/Checkout'
import OrderHistory from './pages/OrderHistory'
import ProductDetail from './pages/ProductDetail'
import AdminProducts from './pages/AdminProducts'
import AdminReviews from './pages/AdminReviews'
import AdminOrders from './pages/AdminOrders'
import AdminNotifications from './components/AdminNotifications'
import AdminNotificationsPage from './pages/AdminNotificationsPage'
import { useAuth } from './context/AuthContext'

function App() {
  const { user } = useAuth()
  return (
    <>
      <Toaster position="top-right" />
      {user?.role === 'Admin' && <AdminNotifications />}
      <Routes>
        <Route path="/" element={<Navigate to="/user-home" replace />} />
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />

        <Route path="/user-home" element={<UserHome />} />

        <Route path="/admin-home" element={<ProtectedRoute role="Admin"><AdminHome /></ProtectedRoute>}/>
        <Route path="/admin/reviews" element={<ProtectedRoute role="Admin"><AdminReviews /></ProtectedRoute>} />
        <Route path="/admin/orders" element={<ProtectedRoute role="Admin"><AdminOrders /></ProtectedRoute>} />
        <Route path="/admin/products" element={<ProtectedRoute role="Admin"><AdminProducts /></ProtectedRoute>} />
        <Route path="/admin/notifications" element={<AdminNotificationsPage />} />

        <Route path="/cart" element={<ProtectedRoute role="User"><Cart /></ProtectedRoute>}/>
        <Route path="/checkout" element={<ProtectedRoute><Checkout role="User"/></ProtectedRoute>} />
        <Route path="/orders" element={<ProtectedRoute><OrderHistory role="User"/></ProtectedRoute>} />

        <Route path="/products" element={<Products />} />
        <Route path="/products/:id" element={<ProductDetail />} />

      </Routes>
    </>
  )
}

export default App
