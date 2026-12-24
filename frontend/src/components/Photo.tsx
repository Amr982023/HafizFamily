import { useImageUrl } from '../hooks/useImage';

export function Photo({ imageId, size = 96, radius = 6 }: { imageId: string | null; size?: number; radius?: number }) {
  const url = useImageUrl(imageId);
  if (!url) {
    return (
      <div
        style={{
          width: size, height: size, borderRadius: radius, flex: 'none',
          background: 'linear-gradient(150deg,#c08261,#8e4e36)', opacity: 0.5,
        }}
      />
    );
  }
  return (
    <img
      src={url}
      alt=""
      style={{ width: size, height: size, objectFit: 'cover', borderRadius: radius, flex: 'none' }}
    />
  );
}
