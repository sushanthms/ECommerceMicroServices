import { useEffect, useState } from "react";
import axiosInstance from '../api/axiosInstance'
import toast from 'react-hot-toast'
import '../styles/ReviewSection.css'

const stars = (n) => '★'.repeat(n) + '☆'.repeat(5 - n);

export default function ReviewSection({ productId }) {
  const [data, setData] = useState(null);
  const [rating, setRating] = useState(0);
  const [comment, setComment] = useState("");
  const [editingId, setEditingId] = useState(null);
  const [filter, setFilter] = useState("");

  const load = () =>
  axiosInstance
    .get(`/reviews/product/${productId}`, { params: { rating: filter || undefined } })
    .then((res) => setData(res.data));

useEffect(() => {
  load();
}, [productId, filter]);

  const reset = () => {
    setEditingId(null);
    setRating(0);
    setComment("");
  };

  const submit = async (e) => {
    e.preventDefault();
    if (rating === 0)
      return toast.error("Please select a star rating");
    try {
      if (editingId)
        await axiosInstance.put(`/reviews/${editingId}`, { rating, comment });
      else
        await axiosInstance.post("/reviews", { productId, rating, comment });
        toast.success(editingId ? "Review updated" : "Review submitted!");
        reset();
        load();
    } catch (err) {
      toast.error(err.response?.data || "Something went wrong");
    }
  };

  const remove = async (id) => {
    if (!window.confirm("Delete this review?"))
      return;
    await axiosInstance.delete(`/reviews/${id}`);
    load();
  };

  function ReviewComment({ text }) {
  const [open, setOpen] = useState(false)
  const isLong = text.length > 100

  return (
    <>
      <p className={`review-comment ${!open && isLong ? 'clamped' : ''}`}>{text}</p>
      {isLong && (<button className="read-more-btn" onClick={() => setOpen(!open)}>{open ? 'Show less' : 'Read more'}</button>)}
    </>
  )
}

  if (!data) return <p>Loading reviews...</p>;

  const avg = Math.round(data.average);

  return (
    <div className="review-section">
      <h2>Customer Reviews</h2>
      <div className="review-summary">
        <div className="rating-overview">
          <h3>{Number(data.average).toFixed(1)} <span>/ 5</span></h3>
          <div className="review-stars">{stars(avg)}</div>
          <p>{data.count} customer review{data.count !== 1 ? "s" : ""}</p>
        </div>
      </div>

      <div className="review-filters">
        <select value={filter} onChange={(e) => setFilter(e.target.value)}>
          <option value="">All stars</option>
          {[5, 4, 3, 2, 1].map((n) => (
            <option key={n} value={n}>{n} stars</option>
          ))}
        </select>
      </div>

      {(data.canReview || editingId) && (
        <form className="review-form" onSubmit={submit}>
          <h4>{editingId ? "Edit your review" : "Write a review"}</h4>
          <div className="star-picker">
            {[1, 2, 3, 4, 5].map((n) => (
              <span key={n} className={n <= rating ? "star filled" : "star"} onClick={() => setRating(n)}>★</span>
            ))}
          </div>
          <textarea value={comment} onChange={(e) => setComment(e.target.value)} placeholder="Share your experience" maxLength={1000} />
          <div className="review-actions">
            <button type="submit" className="review-btn primary">{editingId ? "Update" : "Submit"}</button>
            {editingId && <button type="button" className="review-btn" onClick={reset}>Cancel</button>}
          </div>
        </form>
      )}

      {data.reviews.length === 0 && <p className="review-empty">No reviews yet.</p>}

      {data.reviews.map((r) => r.id === editingId ? null : (
        <div className="review-card" key={r.id}>
          <div className="review-head">
            <div>
              <b>{r.userName}</b>
              {r.isMine && <span className="review-badge">Your review</span>}
            </div>
            <span className="review-date">{new Date(r.createdAt).toLocaleDateString()}</span>
          </div>
          <span className="customer-review-stars">{stars(r.rating)}</span>
          <ReviewComment text={r.comment} />
          {r.isMine && (
            <div className="review-actions">
              <button className="review-btn" onClick={() => { setEditingId(r.id); setRating(r.rating); setComment(r.comment); }}>Edit</button>
              <button className="review-btn danger" onClick={() => remove(r.id)}>Delete</button>
            </div>
          )}
        </div>
      ))}
    </div>
  )
}