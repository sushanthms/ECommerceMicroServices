import i18n from 'i18next'// library that manages translations and languages
import { initReactI18next } from 'react-i18next'// Connects i18next with React
import en from './locales/en.json'
import kn from './locales/kn.json'
import hi from './locales/hi.json'

i18n// translation manager
  .use(initReactI18next)// adds a plugin to i18next, initReactI18next connects the translation manager to React
  .init({
    resources: {
      en: { translation: en },
      kn: { translation: kn },
      hi: { translation: hi }
    },

    lng: localStorage.getItem('language') || 'en',

    fallbackLng: 'en',// if kannada file does not contaisn translation to a word, it uses the english word for it

    interpolation: {
      escapeValue: false
    }
  })

export default i18n
