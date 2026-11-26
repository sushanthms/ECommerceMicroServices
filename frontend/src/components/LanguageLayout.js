
import { useEffect } from 'react'
import { Outlet, Navigate, useParams, useLocation } from 'react-router-dom'
import i18n from '../i18n/i18n'

export default function LanguageLayout() {
  const { lang } = useParams()
  const location = useLocation()

  const supportedLanguages = ['en', 'kn', 'hi']

  useEffect(() => {
    if (supportedLanguages.includes(lang)) {
      i18n.changeLanguage(lang)
      localStorage.setItem('language', lang)
    }
  }, [lang])

  if (!supportedLanguages.includes(lang)) {
    return <Navigate to={`/en${location.pathname.replace(/^\/[^/]+/, '')}`} replace/>
  }

  return <Outlet />// displays the requested page.
}
