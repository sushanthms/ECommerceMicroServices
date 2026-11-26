import { useEffect, useState, useRef, useCallback } from 'react'
import { Link } from 'react-router-dom'
import axiosInstance from '../api/axiosInstance'
import Navbar from '../components/Navbar'
import '../styles/UserHome.css'

export default function UserHome() {
  const [search, setSearch] = useState('')
  const [category, setCategory] = useState('All')
  const [categories, setCategories] = useState(['All'])
  const [sortBy, setSortBy] = useState('default')
  const [products, setProducts] = useState([])
  const [page, setPage] = useState(1)
  const [loadingProducts, setLoadingProducts] = useState(false)
  const [hasMore, setHasMore] = useState(true)

  const [showAllCategories, setShowAllCategories] = useState(false)
  const visibleCategories = showAllCategories ? categories: categories.slice(0, 6)

  const observer = useRef(null)
  const isLoadingRef = useRef(false)

  const loadProducts = useCallback(async () => {
  if (isLoadingRef.current || !hasMore) return

  isLoadingRef.current = true
  setLoadingProducts(true)

  try {
    const response = await axiosInstance.get('/product', {
      params: {
        pageNumber: page,
        pageSize: 10,
        search: search,
        category: category === 'All' ? '' : category,
        sortBy: sortBy
      }
    })

    const newProducts = response.data.items

    setProducts(prevProducts => [...prevProducts, ...newProducts])
    setPage(prevPage => prevPage + 1)

    if (page >= response.data.totalPages) {// If we've reached the last page, we stop requesting more products
      setHasMore(false)
    }

  } catch (error) {
    console.error('Failed to load products:', error)
  } finally {
    isLoadingRef.current = false
    setLoadingProducts(false)
  }
}, [page, hasMore, search, category, sortBy])
// we wrote dependency array for the function because we sue useCallback. If none of the dependency values changes, it reuses the previous function.
// If any dependency changes, it creates a new function.


// React creates a new function whenever the component renders.
// useCallback allows React to reuse the same function until one of its dependencies changes.
// This is useful because we'll attach this function to the last product card.

const lastProductRef = useCallback(node => {// node is the actual HTML element of the last product card.
  if (loadingProducts) return // Suppose the user scrolls quickly. We don't want multiple API requests running simultaneously. If products are already loading, this function stops here.

  if (observer.current) {// disconnect() stops that observer from watching elements.
    observer.current.disconnect()// If, product 10 is the last product. After loading another 10 products, product 20 becomes the last product. We no longer need to watch product 10. We need to watch product 20.
  }

  observer.current = new IntersectionObserver(entries => {// Here we create an observer.
    if (entries[0].isIntersecting && hasMore) {// It monitors whether the element we're watching enters the visible screen area. entries contains information about the elements being observed.
      loadProducts()// entries[0].isIntersecting: The observed product has entered the visible area.
    }
  })

  if (node) {
    observer.current.observe(node)
  }
}, [loadingProducts, hasMore, loadProducts])

useEffect(() => {
  setProducts([])
  setPage(1)
  setHasMore(true)
  isLoadingRef.current = false
}, [search, category, sortBy])

useEffect(() => {
  if (page === 1 && products.length === 0 && hasMore) {
    loadProducts()
  }
}, [page, products.length, hasMore, loadProducts])

useEffect(() => {
  const loadCategories = async () => {
    try {
      const response = await axiosInstance.get('/product/categories')
      setCategories(['All', ...response.data])
    } catch (error) {
      console.error('Failed to load categories:', error)
    }
  }

  loadCategories()
}, [])

  return (
    <div className="user-home">
      <Navbar />

      <section className="user-hero">
        <div className="hero-content">
          <span className="hero-label">YOUR EVERYDAY SHOPPING DESTINATION</span>
          <h1>Find what you love.<br />Shop with confidence.</h1>
          <p>Explore our collection of products and find something you'll love at a great price.</p>
          <a href="#shop-products" className="hero-button">Shop Now</a>
        </div>

        <div className="hero-decoration">
          <div className="hero-circle">
            <span>SHOP</span>
            <strong>SMART</strong>
          </div>
        </div>
      </section>

      <section className="user-benefits">
        <div>
          <span>✓</span>
          <p>Quality Products</p>
        </div>
        <div>
          <span>₹</span>
          <p>Great Prices</p>
        </div>
        <div>
          <span>♡</span>
          <p>Easy Shopping</p>
        </div>
      </section>

      <main className="user-shop" id="shop-products">
        <div className="shop-heading">
          <div>
            <span className="section-label">OUR COLLECTION</span>
            <h2>Explore Products</h2>
            <p>Discover products selected for you.</p>
          </div>
          <span className="product-count">{products.length} products</span>
        </div>

        <div className="shop-controls">
          <div className="product-search">
            <span>⌕</span>
            <input type="text" placeholder="Search products..." value={search} onChange={e => setSearch(e.target.value)}/>
          </div>

          <select value={sortBy} onChange={e => setSortBy(e.target.value)}>
            <option value="default">Sort: Default</option>
            <option value="low">Price: Low to High</option>
            <option value="high">Price: High to Low</option>
            <option value="name">Name: A to Z</option>
          </select>
        </div>

        <div className="category-list">{visibleCategories.map(cat => (<button key={cat} className={category === cat ? 'category-active' : ''} onClick={() => setCategory(cat)}>{cat}</button>))}
        {categories.length > 6 && (<button onClick={() => setShowAllCategories(prev => !prev)}>{showAllCategories ? 'Show Less' : 'Show More'}</button>)}
        </div>

        {loadingProducts && products.length === 0 ? (
          <p className="shop-message">Loading products...</p>
        ) : products.length === 0 ? (
          <div className="shop-empty">
            <h3>No products found</h3>
            <p>Try another search or category.</p>
            <button onClick={() => {setSearch(''); setCategory('All')}}>Clear Filters</button>
          </div>
        ) : (
          <>
          <div className="user-product-grid">
            {products.map((product, index) => (// If the product we are getting by the map function is the last product then we attach the observer(lastProductref)
              <div className="user-product-card" key={product.id} ref={index === products.length - 1? lastProductRef: null}>
                <Link to={`/products/${product.id}`} className="user-product-image">
                  {product.imageUrl ? (<img src={product.imageUrl} alt={product.name}/>
                  ) : (
                    <div className="no-product-image">No Image Available</div>
                  )}
                </Link>

                <div className="user-product-info">
                  <h3>{product.name}</h3>
                  <p className="user-product-desc">{product.description}</p>
                  <p className="user-product-price">₹{Number(product.price).toLocaleString('en-IN')}</p>
                  <p className={product.quantity > 0? 'stock-available': 'stock-unavailable'}>{product.quantity > 0? 'In Stock': 'Out of Stock'}</p>
                  <Link to={`/products/${product.id}`} className="product-view-button">View Product</Link>
                </div>
              </div>
            ))}
          </div>
          {loadingProducts && (<p className="shop-message">Loading more products...</p>)}
          {!hasMore && products.length > 0 && (<p className="shop-message">You've reached the end of the products.</p>)}
        </>
        )}
      </main>

      <footer className="user-footer">
        <h3>Shop with confidence.</h3>
        <p>Thank you for shopping with us.</p>
      </footer>
    </div>
  )
}
