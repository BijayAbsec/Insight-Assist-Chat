export default function InsightMark({ size = 34, className = "" }) {
  return (
    <span className={`insight-mark ${className}`} style={{ width: size, height: size }} aria-label="Insight Assist">
      <svg viewBox="0 0 36 36" width={Math.round(size * 0.52)} height={Math.round(size * 0.52)} aria-hidden="true">
        <path d="M18 5.5 20.8 14.2 29.5 17 20.8 19.8 18 28.5 15.2 19.8 6.5 17 15.2 14.2Z" fill="currentColor" />
        <path d="M27.2 5.8 28.2 8.8 31.2 9.8 28.2 10.8 27.2 13.8 26.2 10.8 23.2 9.8 26.2 8.8Z" fill="currentColor" opacity=".65" />
      </svg>
    </span>
  );
}
