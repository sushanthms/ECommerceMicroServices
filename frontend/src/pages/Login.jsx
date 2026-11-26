import { useState } from 'react'
import toast from 'react-hot-toast'
import { useNavigate, Link } from 'react-router-dom'
import axiosInstance from '../api/axiosInstance'
import { useAuth } from '../context/AuthContext'
import { GoogleLogin } from '@react-oauth/google'
import "../styles/Auth.css"

export default function Login() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  const navigate = useNavigate()
  const { login } = useAuth()

  const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

  function redirectUser(role) {
    navigate(role === 'Admin' ? '/admin-home' : '/user-home')
  }

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')

    if (!emailPattern.test(email)) {
      setError('Please enter a valid email address')
      return
    }

    setLoading(true)

    try {
      const response = await axiosInstance.post('/auth/login', { email, password })
      login(response.data)
      toast.success('Login successful!')
      redirectUser(response.data.role)
    } catch (err) {
      const message = err.response?.data?.message || 'Login failed. Check your credentials.'
      setError(message)
      toast.error(message)
    } finally {
      setLoading(false)
    }
  }

  async function handleGoogleSuccess(response) {
    try {
      const result = await axiosInstance.post('/auth/google-login', {
        idToken: response.credential
      })

      login(result.data)
      toast.success('Login successful!')
      redirectUser(result.data.role)
    } catch (err) {
      toast.error(err.response?.data?.message || 'Google sign-in failed')
    }
  }

  return (
    <div className="auth-page">
      <form className="auth-card" onSubmit={handleSubmit}>
        <h2>Login</h2>

        {error && <p className="error-text">{error}</p>}

        <label>Email</label>
        <input type="email" value={email} onChange={e => setEmail(e.target.value)} required />

        <label>Password</label>
        <input type="password" value={password} onChange={e => setPassword(e.target.value)} required />

        <button type="submit" disabled={loading}>{loading ? 'Logging in...' : 'Login'}</button>

        <GoogleLogin onSuccess={handleGoogleSuccess} onError={() => toast.error('Google sign-in failed')} />

        <p className="switch-link">No account? <Link to="/register">Register</Link></p>
      </form>
    </div>
  )
}