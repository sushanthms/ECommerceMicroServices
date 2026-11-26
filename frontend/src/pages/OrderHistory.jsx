import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import axiosInstance from '../api/axiosInstance'
import Navbar from '../components/Navbar'
import '../styles/OrderHistory.css'

export default function OrderHistory() {
  const [orders, setOrders] = useState([])
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    axiosInstance
      .get('/order/my-orders')
      .then((res) => setOrders(res.data))
      .finally(() => setLoading(false))
  }, [])

  return (
  <div>
    <Navbar />
    <div className="home-page user-theme">
      <h1>My Orders</h1>

      {loading ? (
        <p>Loading...</p>
      ) : orders.length === 0 ? (
        <p>No orders yet.</p>
      ) : (
        <div className="order-list">
          {orders.map((o) => (
            <div className="order-card" key={o.id}>
              <div className="order-header">
                <div>
          
                  <h3>{new Date(o.createdAt).toLocaleDateString()}</h3>
                </div>
                <span className={`status-badge status-${String(o.status).toLowerCase()}`}>{o.status}</span>
              </div>

              <div className="order-items">
                {o.items.map((i, idx) => (
                  <div className="order-item" key={idx}>
                    <div>
                      <Link to={`/products/${i.productId}`} className="order-item-name">{i.productName}</Link>
                      <p className="order-item-meta">Qty {i.quantity} × ₹{i.price.toLocaleString()}</p>
                    </div>
                    <Link to={`/products/${i.productId}#reviews`} className="review-link">Write a review</Link>
                  </div>
                ))}
              </div>

              <div className="order-totals">
                <p><span>Subtotal</span><span>₹{o.subTotal.toLocaleString()}</span></p>
                {o.discountAmount > 0 && (
                  <p className="discount-line">
                    <span>Discount{o.couponCode ? ` (${o.couponCode})` : ''}</span>
                    <span>-₹{o.discountAmount.toLocaleString()}</span>
                  </p>
                )}
                <p className="order-paid">
                  <span>Paid</span>
                  <span>₹{o.totalAmount.toLocaleString()}</span>
                </p>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  </div>
)
}