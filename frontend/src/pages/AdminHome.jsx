import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import toast from 'react-hot-toast'
import axiosInstance from '../api/axiosInstance'
import { useAuth } from '../context/AuthContext'
import Navbar from '../components/Navbar'
import '../styles/AdminHome.css'
import '../styles/AdminOrders.css'

import {BarChart, Bar, XAxis, YAxis, Tooltip, ResponsiveContainer, CartesianGrid} from 'recharts'
// Tooltip	Shows values when hovering

export default function AdminHome() {
  const { user } = useAuth()
  const navigate = useNavigate()

  const [activePopup, setActivePopup] = useState('')
  const [adding, setAdding] = useState(false)
  const [uploading, setUploading] = useState(false)

  const [dashboard, setDashboard] = useState(null)
  const [dashboardLoading, setDashboardLoading] = useState(true)

  const [selectedSalesDate, setSelectedSalesDate] = useState(null)
  const [selectedDayOrders, setSelectedDayOrders] = useState([])
  const [selectedOrder, setSelectedOrder] = useState(null)
  const [ordersLoading, setOrdersLoading] = useState(false)

  const [form, setForm] = useState({
    name: '',
    description: '',
    imageUrl: '',
    category: '',
    price: '',
    quantity: ''
  })

  const [csvFile, setCsvFile] = useState(null)
  const [csvResult, setCsvResult] = useState(null)

  const [selectedProduct, setSelectedProduct] = useState(null)
  const [updatingStock, setUpdatingStock] = useState(false)

  const [chartStartDate, setChartStartDate] = useState(() => {
    const date = new Date()
    date.setDate(date.getDate() - 6)
    return date.toISOString().split('T')[0]
  })

  function closePopup() {
    setActivePopup('')
    setCsvResult(null)
  }

  async function handleAddProduct(e) {
    e.preventDefault()
    setAdding(true)

    try {
      await axiosInstance.post('/product/add', {
        ...form,
        price: parseFloat(form.price),
        quantity: parseInt(form.quantity, 10)
      })

      toast.success('Product added successfully.')
      setForm({
        name: '',
        description: '',
        imageUrl: '',
        category: '',
        price: '',
        quantity: ''
      })
      closePopup()
    } catch (err) {
      toast.error(err.response?.data?.message || 'Failed to add product.')
    } finally {
      setAdding(false)
    }
  }

  async function handleCsvUpload(e) {
    e.preventDefault()

    if (!csvFile) {
      setCsvResult({ error: 'Please choose a CSV file.' })
      return
    }

    setUploading(true)

    const formData = new FormData()
    formData.append('file', csvFile)

    try {
      const res = await axiosInstance.post('/product/upload-csv',
        formData,
        { headers: { 'Content-Type': 'multipart/form-data' } }
      )

      setCsvResult(res.data)
      toast.success(res.data.message)
      setCsvFile(null)
    } catch (err) {
      setCsvResult({
        error: err.response?.data?.message || 'Upload failed.'
      })
    } finally {
      setUploading(false)
    }
  }

  function updateField(e) {
    setForm({ ...form, [e.target.name]: e.target.value })
  }

  useEffect(() => {
  const fetchDashboard = async () => {
    try {
      const response = await axiosInstance.get('/home/admin', {
        params: { startDate: chartStartDate }
      })

      setDashboard(response.data)
    } catch (error) {
      toast.error('Failed to load dashboard data')
    } finally {
      setDashboardLoading(false)
    }
  }

  fetchDashboard()
}, [chartStartDate])

useEffect(() => {
  if (!selectedSalesDate) return

  const fetchDayOrders = async () => {
    try {
      setOrdersLoading(true)

      const response = await axiosInstance.get('/order/admin/all', {
        params: {
          pageNumber: 1,
          pageSize: 50,
          status: 'Paid',
          date: selectedSalesDate
        }
      })

      setSelectedDayOrders(response.data.orders || [])
    } catch (error) {
      toast.error('Failed to load orders for this date')
    } finally {
      setOrdersLoading(false)
    }
  }

  fetchDayOrders()
}, [selectedSalesDate])

function previousWeek() {
  const date = new Date(chartStartDate)
  date.setDate(date.getDate() - 7)
  setChartStartDate(date.toISOString().split('T')[0])
}

function nextWeek() {
  const date = new Date(chartStartDate)
  date.setDate(date.getDate() + 7)
  setChartStartDate(date.toISOString().split('T')[0])
}

async function openStockPopup(product) {
  try {
    const response = await axiosInstance.get(`/product/${product.id}`)
    setSelectedProduct(response.data)
    setActivePopup('stock')
  } catch (error) {
    toast.error('Failed to load product details')
  }
}

async function handleStockUpdate(e) {
  e.preventDefault()
  setUpdatingStock(true)

  try {
    await axiosInstance.put(`/product/${selectedProduct.id}`, {
      ...selectedProduct,
      quantity: parseInt(selectedProduct.quantity, 10)
    })

    toast.success('Stock updated successfully')
    setActivePopup('')

    // Refresh dashboard data
    const response = await axiosInstance.get('/home/admin', {
      params: { startDate: chartStartDate }
    })
    setDashboard(response.data)

  } catch (error) {
    toast.error(error.response?.data?.message || 'Failed to update stock')
  } finally {
    setUpdatingStock(false)
  }
}

  return (
    <div>
      <Navbar />

      <div className="admin-home">
        <h1>Admin Dashboard</h1>
        <p>Welcome, {user?.fullName}</p>

        {dashboardLoading ? (
          <p>Loading dashboard...</p>
        ) : dashboard && (
          <>
            <div className="dashboard-stats">
              <div className="dashboard-stat">
                <h3>Total Sales</h3>
                <h2>₹{Number(dashboard.totalSales).toLocaleString('en-IN')}</h2>
              </div>

              <div className="dashboard-stat">
                <h3>Total Orders</h3>
                <h2>{dashboard.totalOrders}</h2>
              </div>

              <div className="dashboard-stat">
                <h3>Total Customers</h3>
                <h2>{dashboard.totalCustomers}</h2>
              </div>

              <div className="dashboard-stat">
                <h3>Total Products</h3>
                <h2>{dashboard.totalProducts}</h2>
              </div>
            </div>
            <div className="dashboard-chart">
              <div className="chart-header">
                <h2>Daily Sales</h2>

                <div className="chart-navigation">
                  <button onClick={previousWeek}>Previous</button>
                  <button onClick={nextWeek} disabled={chartStartDate >= new Date( Date.now() - 6 * 86400000).toISOString().split('T')[0]}>Next</button>
                </div>
              </div>

              <ResponsiveContainer width="100%" height={280}>
                <BarChart data={dashboard.dailySales || []}>
                  <CartesianGrid strokeDasharray="3 3" vertical={false} />
                  <XAxis dataKey="day" />
                  <YAxis />
                  <Tooltip formatter={(value) => `₹${Number(value).toLocaleString('en-IN')}`} />
                  <Bar dataKey="sales" fill="#334e8c" radius={[5, 5, 0, 0]} cursor="pointer" onClick={(data) => {setSelectedSalesDate(data.payload.date)}}/>
                </BarChart>
              </ResponsiveContainer>

              {selectedSalesDate && (
              <div className="table-container" style={{ marginTop: '25px' }}>
                <h3>Paid Orders on {new Date(`${selectedSalesDate}T00:00:00`).toLocaleDateString('en-IN')}</h3>

                {ordersLoading ? (
                  <p>Loading orders...</p>
                ) : selectedDayOrders.length === 0 ? (
                  <p>No paid orders on this date.</p>
                ) : (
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
                      {selectedDayOrders.map(order => (
                        <tr key={order.id}>
                          <td>#{order.id}</td>
                          <td>{order.customerName}</td>
                          <td>{order.customerEmail}</td>
                          <td>{new Date(order.createdAt).toLocaleDateString('en-IN')}</td>
                          <td>{order.items.length}</td>
                          <td>₹{Number(order.totalAmount).toLocaleString('en-IN')}</td>
                          <td>{order.status}</td>
                          <td>
                            <button
                              className="view-order-btn"
                              onClick={() => setSelectedOrder(order)}
                            >
                              View Details
                            </button>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                )}
              </div>
            )}
            </div>

            <div className="dashboard-stock">
              <h2>Low Stock Products</h2>

              {dashboard.lowStockProducts.length === 0 ? (
                <p>All products have sufficient stock.</p>
              ) : (
                <div className="table-container">
                  <table>
                    <thead>
                      <tr>
                        <th>Product ID</th>
                        <th>Product Name</th>
                        <th>Available Quantity</th>
                        <th>Action</th>
                      </tr>
                    </thead>

                    <tbody>
                      {dashboard.lowStockProducts.map(product => (
                        <tr key={product.id}>
                          <td>{product.id}</td>
                          <td>{product.name}</td>
                          <td>{product.quantity}</td>
                          <td><button className="edit-stock-btn" onClick={() => openStockPopup(product)}>Edit Stock</button></td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </>
        )}

        <div className="admin-options">
          <div className="admin-option">
            <h2>Add Product</h2>
            <p>Add a new product to your store.</p>
            <button onClick={() => setActivePopup('add')}>
              Add Product
            </button>
          </div>

          <div className="admin-option">
            <h2>Bulk Upload</h2>
            <p>Import multiple products using a CSV file.</p>
            <button onClick={() => setActivePopup('csv')}>
              Upload CSV
            </button>
          </div>

          <div className="admin-option">
            <h2>View Orders</h2>
            <p>View and manage customer orders.</p>
            <button onClick={() => navigate('/admin/orders')}>Manage Orders</button>
          </div>

          <div className="admin-option">
            <h2>Manage Reviews</h2>
            <p>View and manage customer reviews.</p>
            <button onClick={() => navigate('/admin/reviews')}>
              Manage Reviews
            </button>
          </div>
        </div>
      </div>

      {/* Add Product Popup */}
      {activePopup === 'add' && (
        <div className="admin-modal-overlay" onClick={closePopup}>
          <div className="admin-modal" onClick={e => e.stopPropagation()}>
            <h2>Add Product</h2>

            <form onSubmit={handleAddProduct}>
              <label>Product Name</label>
              <input name="name" value={form.name} onChange={updateField} required />

              <label>Description</label>
              <input name="description" value={form.description} onChange={updateField} />

              <label>Image URL</label>
              <input name="imageUrl" value={form.imageUrl} onChange={updateField} placeholder="https://..." />

              <label>Category</label>
              <input name="category" value={form.category} onChange={updateField} />

              <label>Price</label>
              <input name="price" type="number" min="0" step="0.01" value={form.price} onChange={updateField} required />

              <label>Quantity</label>
              <input name="quantity" type="number" min="0" value={form.quantity} onChange={updateField} required />

              <div className="modal-actions">
                <button type="submit" disabled={adding}>{adding ? 'Adding...' : 'Add Product'}</button>
                <button type="button" className="secondary-btn" onClick={closePopup}>Cancel</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* CSV Upload Popup */}
      {activePopup === 'csv' && (
        <div className="admin-modal-overlay" onClick={closePopup}>
          <div className="admin-modal" onClick={e => e.stopPropagation()}>
            <h2>Upload Products CSV</h2>

            <p className="csv-hint">Format: Name,Price,Quantity,Description,ImageUrl,Category</p>

            <form onSubmit={handleCsvUpload}>
              <input type="file" accept=".csv" onChange={e => setCsvFile(e.target.files[0] || null)}/>

              {csvResult?.error && (<p className="error-text">{csvResult.error}</p>)}

              {csvResult?.message && (
                <>
                  <p className="success-text">{csvResult.message}</p>
                  {csvResult.errors?.length > 0 && (
                    <ul>
                      {csvResult.errors.map((error, i) => (
                        <li key={i}>{error}</li>
                      ))}
                    </ul>
                  )}
                </>
              )}

              <div className="modal-actions">
                <button type="submit" disabled={uploading}>{uploading ? 'Uploading...' : 'Upload CSV'}</button>
                <button type="button" className="secondary-btn" onClick={closePopup}>Close</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {activePopup === 'stock' && selectedProduct && (
                <div className="admin-modal-overlay" onClick={closePopup}>
                  <div className="admin-modal" onClick={e => e.stopPropagation()}>
                    <h2>Edit Product Stock</h2>

                    <form onSubmit={handleStockUpdate}>
                      <label>Product Name</label>
                      <input value={selectedProduct.name} disabled />

                      <label>Available Quantity</label>
                      <input type="number" min="0" value={selectedProduct.quantity}
                        onChange={e =>
                          setSelectedProduct({
                            ...selectedProduct,
                            quantity: e.target.value
                          })
                        }
                        required
                      />

                      <div className="modal-actions">
                        <button type="submit" disabled={updatingStock}>{updatingStock ? 'Updating...' : 'Update Stock'}</button>
                        <button type="button" className="secondary-btn" onClick={closePopup}>Cancel</button>
                      </div>
                    </form>
                  </div>
                </div>
              )}

              {/* Order Details Popup */}
              {selectedOrder && (
                <div className="order-modal-overlay" onClick={() => setSelectedOrder(null)}>
                  <div className="order-modal" onClick={e => e.stopPropagation()}>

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
                              <td>₹{Number(item.price).toLocaleString('en-IN')}</td>
                              <td>{item.quantity}</td>
                              <td>₹{(item.price * item.quantity).toLocaleString('en-IN')}</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>

                    <div className="order-total-details">
                      <p>Subtotal: <strong> ₹{Number(selectedOrder.subTotal).toLocaleString('en-IN')}</strong></p>
                      <p>Discount: <strong> ₹{Number(selectedOrder.discountAmount).toLocaleString('en-IN')}</strong></p>
                      {selectedOrder.couponCode && (<p>Coupon: <strong>{selectedOrder.couponCode}</strong></p>)}
                      <h3>Total: ₹{Number(selectedOrder.totalAmount).toLocaleString('en-IN')}</h3>
                    </div>

                  </div>
                </div>
              )}
    </div>
  )
}
