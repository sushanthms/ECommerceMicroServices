import { useEffect } from 'react'
import * as signalR from '@microsoft/signalr'
import toast from 'react-hot-toast'

export default function AdminNotifications() {
  useEffect(() => {
    const connection = new signalR.HubConnectionBuilder()
      .withUrl('http://localhost:5000/hubs/reviews', {
        accessTokenFactory: () => localStorage.getItem('token'),
      })
      .withAutomaticReconnect()
      .build()

    connection.on('NewReview', (r) => {
      toast(`New ${r.rating}★ review on ${r.productName}`)
      // tells any open page that cares (the Reviews page) to refresh. it announces that the event has occurred.
      window.dispatchEvent(new Event('new-review'))// Creates a custom browser event with the name new-review.
    })// addEventListener() in the adminreviews page listens for the new-review event.

    connection.start().catch((err) => console.error('SignalR error:', err))

    return () => { connection.stop() }
  }, [])

  return null
}