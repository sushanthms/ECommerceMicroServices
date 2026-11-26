import { useEffect, useState } from 'react'
import toast from 'react-hot-toast'
import axiosInstance from '../api/axiosInstance'
import Navbar from '../components/Navbar'
import '../styles/AdminOrders.css'

export default function AdminOrders() {
  const [orders, setOrders] = useState([])
  const [loading, setLoading] = useState(true)
  const [selectedOrder, setSelectedOrder] = useState(null)
  const [status, setStatus] = useState('All')
  const [pageNumber, setPageNumber] = useState(1)
  const [totalPages, setTotalPages] = useState(1)
  const [totalOrders, setTotalOrders] = useState(0)
  const [selectedDate, setSelectedDate] = useState('')

 useEffect(() => {
  const fetchOrders = async () => {
    try {
      const response = await axiosInstance.get('/order/admin/all', {
        params: {
          pageNumber,
          pageSize: 10,
          status,
          date: selectedDate || null
        }
      })

      setOrders(response.data.orders)
      setTotalOrders(response.data.totalOrders)
      setTotalPages(response.data.totalPages)

    } catch (error) {
      toast.error('Failed to load orders')
    } finally {
      setLoading(false)
    }
  }

  fetchOrders()
}, [pageNumber, status, selectedDate])

  return (
    <div className="admin-orders-page">
      <Navbar />

      <div className="admin-orders-container">
        <h1>Manage Orders</h1>
        <p>View and manage customer orders.</p>

        <div className="orders-filter">
        <label>Filter by Status:</label>

        <select value={status} onChange={(e) => {setStatus(e.target.value); setPageNumber(1)}}>
            <option value="All">All Orders</option>
            <option value="Paid">Paid</option>
            <option value="Pending">Pending</option>
            <option value="Failed">Failed</option>
        </select>

        <label>Filter by Date:</label>
        <input type="date" value={selectedDate} onChange={(e) => {setSelectedDate(e.target.value); setPageNumber(1)}}/>

        <span>Total Orders: {totalOrders}</span>
        </div>

        {loading ? (
          <p>Loading orders...</p>
        ) : orders.length === 0 ? (
          <p>No orders found.</p>
        ) : (
          <div className="table-container">
            <table className="orders-table">
              <thead>
                <tr>
                  <th>Order ID</th>
                  <th>Customer</th>
                  <th>Email</th>
                  <th>Date</th>
                  <th>Items</th>
                  <th>Total</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>

              <tbody>
                {orders.map(order => (
                  <tr key={order.id}>
                    <td>#{order.id}</td>
                    <td>{order.customerName}</td>
                    <td>{order.customerEmail}</td>
                    <td>{new Date(order.createdAt).toLocaleDateString('en-IN')}</td>
                    <td>{order.items.length}</td>
                    <td>₹{order.totalAmount.toLocaleString('en-IN')}</td>
                    <td>{order.status}</td>
                    <td><button className="view-order-btn" onClick={() => setSelectedOrder(order)}>View Details</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
            
            {selectedOrder && (
            <div className="order-modal-overlay">
                <div className="order-modal">
                <button className="close-order-modal" onClick={() => setSelectedOrder(null)}>×</button>

                <h2>Order #{selectedOrder.id}</h2>

                <div className="order-customer-info">
                    <p><strong>Customer:</strong> {selectedOrder.customerName}</p>
                    <p><strong>Email:</strong> {selectedOrder.customerEmail}</p>
                    <p><strong>Date:</strong> {new Date(selectedOrder.createdAt).toLocaleString('en-IN')}</p>
                    <p><strong>Status:</strong> {selectedOrder.status}</p>
                </div>

                <h3>Ordered Products</h3>

                <div className="table-container">
                    <table className="orders-table">
                    <thead>
                        <tr>
                        <th>Product</th>
                        <th>Price</th>
                        <th>Quantity</th>
                        <th>Subtotal</th>
                        </tr>
                    </thead>

                    <tbody>
                        {selectedOrder.items.map((item, index) => (
                        <tr key={index}>
                            <td>{item.productName}</td>
                            <td>₹{item.price.toLocaleString('en-IN')}</td>
                            <td>{item.quantity}</td>
                            <td>₹{(item.price * item.quantity).toLocaleString('en-IN')}</td>
                        </tr>
                        ))}
                    </tbody>
                    </table>
                </div>

                <div className="order-total-details">
                    <p>Subtotal:<strong> ₹{selectedOrder.subTotal.toLocaleString('en-IN')}</strong></p>
                    <p>Discount:<strong> ₹{selectedOrder.discountAmount.toLocaleString('en-IN')}</strong></p>
                    {selectedOrder.couponCode && (<p>Coupon: <strong>{selectedOrder.couponCode}</strong></p>)}
                    <h3>Total: ₹{selectedOrder.totalAmount.toLocaleString('en-IN')}</h3>
                </div>
                </div>
            </div>
            )}
          </div>
        )}
      </div>
    </div>
  )
}