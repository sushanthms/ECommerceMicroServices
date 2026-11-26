import { useEffect, useState } from 'react'
import axiosInstance from '../api/axiosInstance'
import Navbar from '../components/Navbar'
import toast from 'react-hot-toast'
import '../styles/Products.css'

const emptyForm = {
  name: '',
  description: '',
  imageUrl: '',
  category: '',
  price: '',
  quantity: '',
}

export default function AdminProducts() {
  const [products, setProducts] = useState([])
  const [categories, setCategories] = useState([])
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)

  const [searchTerm, setSearchTerm] = useState('')
  const [minPrice, setMinPrice] = useState('')
  const [maxPrice, setMaxPrice] = useState('')
  const [category, setCategory] = useState('')
  const [inStockOnly, setInStockOnly] = useState(false)

  const [pageNumber, setPageNumber] = useState(1)
  const [totalPages, setTotalPages] = useState(1)
  const pageSize = 20

  const [editingId, setEditingId] = useState(null)
  const [editForm, setEditForm] = useState(emptyForm)

  useEffect(() => {
    axiosInstance
      .get('/product/categories')
      .then((res) => setCategories(res.data))
      .catch(() => setCategories([]))
  }, [])

  useEffect(() => {
    loadProducts()
  }, [searchTerm, minPrice, maxPrice, category, inStockOnly, pageNumber])

  function loadProducts() {
    setLoading(true)

    axiosInstance
      .get('/product', {
        params: {
          search: searchTerm || undefined,
          minPrice: minPrice || undefined,
          maxPrice: maxPrice || undefined,
          category: category || undefined,
          inStockOnly: inStockOnly || undefined,
          pageNumber,
          pageSize,
        },
      })
      .then((res) => {
        setProducts(res.data.items)
        setTotalPages(res.data.totalPages)
      })
      .catch(() => toast.error('Failed to load products'))
      .finally(() => setLoading(false))
  }

  function handleEdit(product) {
    setEditingId(product.id)

    setEditForm({
      name: product.name,
      description: product.description || '',
      imageUrl: product.imageUrl || '',
      category: product.category || '',
      price: product.price,
      quantity: product.quantity,
    })
  }

  function handleFormChange(e) {
    const { name, value } = e.target
    setEditForm((prev) => ({ ...prev, [name]: value }))
  }

  function getVisiblePages() {
  return [pageNumber - 1, pageNumber, pageNumber + 1]
    .filter(p => p >= 1 && p <= totalPages)
}

  async function handleSave(id) {
    if (!editForm.name.trim() || editForm.price === '' || editForm.quantity === '') {
      toast.error('Name, price and quantity are required')
      return
    }

    if (Number(editForm.price) < 0 || Number(editForm.quantity) < 0) {
      toast.error('Price and quantity cannot be negative')
      return
    }

    try {
        setSaving(true)

      await axiosInstance.put(`/product/${id}`, {
        ...editForm,
        price: Number(editForm.price),
        quantity: Number(editForm.quantity),
      })

      toast.success('Product updated successfully')
      closeEditModal()
      loadProducts()
    } catch (error) {
      toast.error(error.response?.data?.message || 'Failed to update product')
    } finally{
        setSaving(false)
    }
  }

  function closeEditModal() {
  setEditingId(null)
  setEditForm(emptyForm)
}

  function clearFilters() {
    setSearchTerm('')
    setMinPrice('')
    setMaxPrice('')
    setCategory('')
    setInStockOnly(false)
    setPageNumber(1)
  }

  return (
    <div>
      <Navbar />

      <div className="home-page user-theme">
        <h1>Manage Products</h1>

        <input type="text" placeholder="Search products..." value={searchTerm} onChange={(e) => {setSearchTerm(e.target.value); setPageNumber(1)}}className="search-input"/>

        <div className="filter-bar">
          <input type="number" placeholder="Min price" value={minPrice} onChange={(e) => {setMinPrice(e.target.value); setPageNumber(1)}}/>
          <input type="number" placeholder="Max price" value={maxPrice} onChange={(e) => {setMaxPrice(e.target.value); setPageNumber(1)}}/>
          <select value={category} onChange={(e) => {setCategory(e.target.value); setPageNumber(1)}}>
            <option value="">All categories</option>{categories.map((c) => (<option key={c} value={c}>{c}</option>
            ))}
          </select>

          <label className="checkbox-label">
            <input type="checkbox" checked={inStockOnly} onChange={(e) => {setInStockOnly(e.target.checked); setPageNumber(1)}}/>In stock only</label>
          <button className="cancel-btn" onClick={clearFilters}>Clear filters</button>
        </div>

        {loading ? (
          <p>Loading products...</p>
        ) : products.length === 0 ? (
          <p>No products found.</p>
        ) : (
          <div className="product-grid">
            {products.map((p) => (
                <div className="product-card" key={p.id}>
                <div className="product-image-wrap">
                    {p.imageUrl ? (
                    <img src={p.imageUrl} alt={p.name} className="product-image" />
                    ) : (
                    <div className="product-image-placeholder">No image</div>
                    )}
                </div>

                <h3 className="product-name">{p.name}</h3>
                <p className="product-category">Category: {p.category || 'Not specified'}</p>
                <p className="product-desc">{p.description}</p>
                <p className="product-price">Price: ₹{p.price.toLocaleString()}</p>
                <p className="product-stock">Stock: {p.quantity}</p>
                <button className="product-action-btn" onClick={() => handleEdit(p)}>Edit Product</button>
                </div>
            ))}
            </div>
        )}

        {editingId !== null && (
        <div className="admin-modal-overlay" onClick={closeEditModal}>
            <div className="admin-edit-modal" onClick={(e) => e.stopPropagation()}>
            <div className="admin-modal-header">
                <h2>Edit Product</h2>
                <button type="button" onClick={closeEditModal} className="admin-modal-close">×</button>
            </div>

            <form onSubmit={(e) => { e.preventDefault(); handleSave(editingId) }}>
                <div className="admin-product-edit">
                <label>Product Name</label>
                <input name="name" value={editForm.name} onChange={handleFormChange} required />

                <label>Description</label>
                <textarea name="description" value={editForm.description} onChange={handleFormChange} />

                <label>Image URL</label>
                <input name="imageUrl" value={editForm.imageUrl} onChange={handleFormChange} />

                <label>Category</label>
                <input name="category" value={editForm.category} onChange={handleFormChange} required />

                <label>Price</label>
                <input name="price" type="number" min="0" step="0.01" value={editForm.price} onChange={handleFormChange} required />

                <label>Quantity</label>
                <input name="quantity" type="number" min="0" value={editForm.quantity} onChange={handleFormChange} required />
                </div>

                <div className="admin-edit-actions">
                <button type="submit" disabled={saving}>{saving ? 'Saving...' : 'Save Changes'}</button>
                <button type="button" className="admin-edit-cancel" onClick={closeEditModal} disabled={saving}>Cancel</button>
                </div>
            </form>
            </div>
        </div>
        )}

        {totalPages > 1 && (
          <div className="pagination-bar">
            <button onClick={() => setPageNumber(p => Math.max(1, p - 1))} disabled={pageNumber === 1}>«</button>

            {pageNumber > 2 && (
                <>
                <button onClick={() => setPageNumber(1)}>1</button>
                {pageNumber > 3 && <span>...</span>}
                </>
            )}

            {getVisiblePages().map(page => (
                <button
                key={page}
                className={page === pageNumber ? 'pagination-active' : ''}
                onClick={() => setPageNumber(page)}
                >
                {page}
                </button>
            ))}

            {pageNumber < totalPages - 1 && (
                <>
                {pageNumber < totalPages - 2 && <span>...</span>}
                <button onClick={() => setPageNumber(totalPages)}>{totalPages}</button>
                </>
            )}

            <button onClick={() => setPageNumber(p => Math.min(totalPages, p + 1))} disabled={pageNumber === totalPages}>»</button>
            </div>
        )}
      </div>
    </div>
  )
}
