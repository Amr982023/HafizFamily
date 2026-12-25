import { useState } from 'react';
import { useImageUrl } from '../hooks/useImage';

export function Photo({ imageId, size = 96, radius = 6, full = false, width, height }: {
  imageId: string | null;
  size?: number;
  radius?: number;
  full?: boolean;
  width?: number | string;
  height?: number | string;
}) {
  const url = useImageUrl(imageId, !full);
  const [broken, setBroken] = useState(false);
  const show = url && !broken;

  const box: React.CSSProperties = {
    width: width ?? size,
    height: height ?? size,
    borderRadius: radius,
    flex: 'none',
    background: show ? undefined : 'linear-gradient(150deg,#c08261,#8e4e36)',
    opacity: show ? 1 : 0.55,
    objectFit: 'cover',
  };

  if (!show) return <div style={box} />;
  return <img src={url!} alt="" style={box} onError={() => setBroken(true)} />;
}
