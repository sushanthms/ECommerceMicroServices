import { useEffect, useState } from 'react'
import axiosInstance from '../api/axiosInstance'
import Navbar from '../components/Navbar'
import toast from 'react-hot-toast'
import { useNavigate } from 'react-router-dom'
import '../styles/Cart.css'

export default function Cart() {
  const [items, setItems] = useState([])
  const [selectedIds, setSelectedIds] = useState([])
  const [loading, setLoading] = useState(true)
  const [removingId, setRemovingId] = useState(null)
  const navigate = useNavigate()

  useEffect(() => {
    loadCart()
  }, [])

  async function loadCart() {
    setLoading(true)
    try {
      const res = await axiosInstance.get('/cart')
      setItems(res.data)
      setSelectedIds(res.data.map(item => item.productId))
    } catch (err) {
      console.error('Failed to load cart', err)
    } finally {
      setLoading(false)
    }
  }

  function toggleSelection(productId) {
    setSelectedIds(prev => prev.includes(productId)? prev.filter(id => id !== productId): [...prev, productId]
    )
  }

  async function handleRemove(cartItemId) {
    setRemovingId(cartItemId)
    try {
      await axiosInstance.delete(`/cart/remove/${cartItemId}`)

      const removedItem = items.find(i => i.cartItemId === cartItemId)

      setItems(prev => prev.filter(i => i.cartItemId !== cartItemId))

      if (removedItem) {
        setSelectedIds(prev =>
          prev.filter(id => id !== removedItem.productId)
        )
      }

      toast.success('Removed from cart.')
    } catch (err) {
      toast.error('Failed to remove item.')
    } finally {
      setRemovingId(null)
    }
  }

  const selectedItems = items.filter(item =>
    selectedIds.includes(item.productId)
  )

  const total = selectedItems.reduce(
    (sum, item) => sum + item.price * item.quantity, 0
  )

  function proceedToCheckout() {
    if (selectedItems.length === 0) {
      toast.error('Please select at least one product.')
      return
    }

    navigate('/checkout', {
      state: { selectedProductIds: selectedIds }
    })
  }

  return (
    <div>
      <Navbar />

      <div className="home-page user-theme">
        <h1>Your Cart</h1>

        {loading ? (
          <p>Loading...</p>
        ) : items.length === 0 ? (
          <p>Your cart is empty. Go to Products to add something.</p>
        ) : (
          <div className="panel" style={{ marginTop: 20 }}>
            <table className="product-table">
              <thead>
                <tr>
                  <th>Select</th>
                  <th>Product</th>
                  <th>Price</th>
                  <th>Quantity</th>
                  <th>Subtotal</th>
                  <th></th>
                </tr>
              </thead>

              <tbody>
                {items.map(item => (
                  <tr key={item.cartItemId}>
                    <td>
                      <input
                        type="checkbox"
                        checked={selectedIds.includes(item.productId)}
                        onChange={() => toggleSelection(item.productId)}
                      />
                    </td>

                    <td>{item.name}</td>
                    <td>₹{item.price.toLocaleString()}</td>
                    <td>{item.quantity}</td>
                    <td>
                      ₹{(item.price * item.quantity).toLocaleString()}
                    </td>

                    <td>
                      <button
                        className="cancel-btn"
                        onClick={() => handleRemove(item.cartItemId)}
                        disabled={removingId === item.cartItemId}
                      >
                        {removingId === item.cartItemId
                          ? 'Removing...'
                          : 'Remove'}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>

            <p className="cart-total">
              Selected total: ₹{total.toLocaleString()}
            </p>

            <p>
              {selectedItems.length} of {items.length} products selected
            </p>

            <button
              className="add-to-cart-btn"
              onClick={proceedToCheckout}
              style={{ marginTop: 16 }}
            >
              Proceed to Checkout
            </button>
          </div>
        )}
      </div>
    </div>
  )
}
