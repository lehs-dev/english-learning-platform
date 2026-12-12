import { useState } from 'react';
import type { FormEvent } from 'react';
import type { Props } from './types/CourseReviewForm/Props';

export type { CourseReviewInput } from './types/CourseReviewForm/CourseReviewInput';

export function CourseReviewForm({ review, busy, onSubmit }: Props) {
  const [rating, setRating] = useState(review?.rating ?? 0);
  const [body, setBody] = useState(review?.body ?? '');
  const valid =
    Number.isInteger(rating) &&
    rating >= 1 &&
    rating <= 5 &&
    body.trim().length <= 2000;

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || !valid) return;
    onSubmit({
      rating,
      body: body.trim() || null,
      revision: review?.revision ?? null,
    });
  }

  return (
    <form onSubmit={submit}>
      <fieldset disabled={busy}>
        <legend>Đánh giá khóa học</legend>
        <label>
          Số sao
          <select
            required
            value={rating || ''}
            onChange={event => setRating(Number(event.target.value))}
          >
            <option value="">Chọn từ 1 đến 5 sao</option>
            {[1, 2, 3, 4, 5].map(value => (
              <option
                key={value}
                value={value}
              >
                {value} sao
              </option>
            ))}
          </select>
        </label>
        <label>
          Nhận xét (không bắt buộc)
          <textarea
            maxLength={2000}
            value={body}
            onChange={event => setBody(event.target.value)}
          />
        </label>
        <button
          type="submit"
          disabled={busy || !valid}
        >
          {busy ? 'Đang lưu…' : 'Lưu đánh giá'}
        </button>
      </fieldset>
    </form>
  );
}
