import { useEffect, useState } from 'react'
import { Link, useParams, useNavigate } from 'react-router-dom'
import toast from 'react-hot-toast'
import axiosInstance from '../api/axiosInstance'
import Navbar from '../components/Navbar'
import ReviewSection from '../components/ReviewSection'
import { useAuth } from '../context/AuthContext'
import '../styles/ProductDetail.css'

export default function ProductDetail() {
  const { id } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()

  const [product, setProduct] = useState(null)
  const [related, setRelated] = useState([])
  const [loading, setLoading] = useState(true)
  const [notFound, setNotFound] = useState(false)
  const [quantity, setQuantity] = useState(1)
  const [adding, setAdding] = useState(false)
  const [showLoginPopup, setShowLoginPopup] = useState(false)

  useEffect(() => {
    setLoading(true)
    setNotFound(false)
    setProduct(null)
    setQuantity(1)

    axiosInstance.get(`/product/${id}`)
      .then(res => setProduct(res.data))
      .catch(() => {
        setProduct(null)
        setNotFound(true)
      })
      .finally(() => setLoading(false))

    axiosInstance.get(`/product/${id}/related`, {
      params: { count: 10 }
    })
      .then(res => setRelated(res.data))
      .catch(() => setRelated([]))

  }, [id])

  async function handleAddToCart() {

    if (!user) {
      setShowLoginPopup(true)
      return
    }

    if (product.quantity <= 0) {
      toast.error('Out of stock')
      return
    }

    setAdding(true)

    try {
      await axiosInstance.post('/cart/add', {
        productId: product.id,
        quantity: quantity
      })

      toast.success('Added to cart!')
    } catch (err) {
      toast.error(err.response?.data?.message || 'Failed to add')
    } finally {
      setAdding(false)
    }
  }

  return (
    <div>
      <Navbar />

      <div className="home-page user-theme product-detail-page">
        <Link to="/products" className="back-link">← Back to products</Link>

        {loading ? (
          <p>Loading...</p>
        ) : notFound || !product ? (
          <p>This product does not exist.</p>
        ) : (
          <>
            <div className="detail-layout">

              <div className="detail-image">
                {product.imageUrl ? (
                  <img src={product.imageUrl} alt={product.name} />
                ) : (
                  <div className="product-image-placeholder">No image</div>
                )}
              </div>

              <div className="detail-info">
                <h1>{product.name}</h1>

                {product.reviewCount > 0 && (<p className="rating-line">⭐ {product.averageRating} ({product.reviewCount} reviews)</p>)}
                <p className="detail-price">₹{product.price.toLocaleString('en-IN')}</p>
                <p className="product-stock">{product.quantity > 0? `In stock: ${product.quantity}`: 'Out of stock'}</p>

                <p>{product.description}</p>

                <div className="detail-actions">
                  <div className="qty-stepper">
                    <button onClick={() => setQuantity(Math.max(1, quantity - 1))}>-</button>
                    <span>{quantity}</span>
                    <button onClick={() => setQuantity(Math.min(product.quantity, quantity + 1))} disabled={quantity >= product.quantity}>+</button>
                  </div>

                  <button className="add-to-cart-btn" onClick={handleAddToCart} disabled={adding || product.quantity <= 0}>
                    {product.quantity <= 0? 'Out of Stock': adding ? 'Adding...' : 'Add to Cart'}
                  </button>
                </div>
              </div>
            </div>

            <ReviewSection productId={product.id} />

            {related.length > 0 && (
              <>
                <h2 className="related-title">More in {product.category}</h2>

                <div className="product-grid">
                  {related.map(r => (
                    <Link to={`/products/${r.id}`} className="product-card card-link" key={r.id}
                    >
                      <div className="product-image-wrap">
                        {r.imageUrl ? (
                          <img src={r.imageUrl} alt={r.name} className="product-image"/>
                        ) : (
                          <div className="product-image-placeholder">No image</div>
                        )}
                      </div>

                      <h3>{r.name}</h3>
                      <p className="product-price">₹{r.price.toLocaleString('en-IN')}</p>
                      <p className="product-stock">Stock: {r.quantity}</p>
                    </Link>
                  ))}
                </div>
              </>
            )}
          </>
        )}
      </div>

      {showLoginPopup && (
        <div className="login-popup-overlay">
          <div className="login-popup">
            <button className="login-popup-close" onClick={() => setShowLoginPopup(false)}>×</button>
            <div className="login-popup-icon">🛒</div>
            <h2>Login Required</h2>
            <p>Please log in to your account to add products to your cart.</p>
            <button className="login-popup-btn" onClick={() => navigate('/login')}>Login</button>
            <button className="login-popup-register" onClick={() => navigate('/register')}>Create an Account</button>
          </div>
        </div>
      )}
    </div>
  )
}
