import { OrbitControls, PerspectiveCamera, useGLTF } from '@react-three/drei';
import { Canvas, useFrame, useThree } from '@react-three/fiber';
import { useEffect, useRef, useState, type ComponentRef } from 'react';
import { MathUtils, Mesh, MeshStandardMaterial, type Group } from 'three';

const MODEL_URL = '/models/mannequin.glb';
const TAPE_NODE = 'bust-tape';
/** Kamera mankene hafif yukarıdan bakar; dikey açı sabittir. */
const POLAR_ANGLE = MathUtils.degToRad(80);
const CAMERA_DISTANCE = 7.6;
const BREATHS_PER_SECOND = 0.3;

export type BustGuideSceneProps = {
  /** Mankenin dönüşü, derece (-180 – 180). */
  angle: number;
  onAngleChange: (angle: number) => void;
  onReady: () => void;
};

function Mannequin({ animate, onReady }: { animate: boolean; onReady: () => void }) {
  // Dosya sıkıştırılmamıştır; Draco ve Meshopt çözücüleri indirilmez.
  const { scene } = useGLTF(MODEL_URL, false, false);
  const mannequin = useRef<Group>(null);

  useEffect(onReady, [onReady]);

  useFrame(({ clock }) => {
    if (!animate) return;
    const tape = mannequin.current?.getObjectByName(TAPE_NODE);
    if (!(tape instanceof Mesh)) return;
    if (!(tape.material instanceof MeshStandardMaterial)) return;
    const breath = (1 - Math.cos(clock.elapsedTime * BREATHS_PER_SECOND * 2 * Math.PI)) / 2;
    tape.material.emissive.copy(tape.material.color);
    tape.material.emissiveIntensity = breath * 0.6;
    for (const node of [tape, mannequin.current?.getObjectByName(`${TAPE_NODE}-ticks`)]) {
      node?.scale.set(1 + breath * 0.025, 1, 1 + breath * 0.025);
    }
  });

  return <primitive ref={mannequin} object={scene} />;
}

function TurnControls({ angle, onAngleChange }: Omit<BustGuideSceneProps, 'onReady'>) {
  const controls = useRef<ComponentRef<typeof OrbitControls>>(null);
  const invalidate = useThree((state) => state.invalidate);

  // Kaydırıcıdan gelen açı kameraya uygulanır; sürüklemeden gelen açı zaten aynıdır.
  useEffect(() => {
    const current = controls.current;
    if (!current) return;
    const target = -MathUtils.degToRad(angle);
    const difference = Math.abs(current.getAzimuthalAngle() - target) % (2 * Math.PI);
    if (Math.min(difference, 2 * Math.PI - difference) < MathUtils.degToRad(0.6)) return;
    current.setAzimuthalAngle(target);
    invalidate();
  }, [angle, invalidate]);

  return (
    <OrbitControls
      ref={controls}
      enableZoom={false}
      enablePan={false}
      enableDamping={false}
      minPolarAngle={POLAR_ANGLE}
      maxPolarAngle={POLAR_ANGLE}
      onChange={() => {
        if (!controls.current) return;
        onAngleChange(Math.round(-MathUtils.radToDeg(controls.current.getAzimuthalAngle())));
      }}
    />
  );
}

/**
 * Göğüs çevresi rehberinin 3D sahnesi (g6-13). three, fiber ve drei yalnızca bu dosyadan içe
 * aktarılır; dosya BustGuide3D içinde React.lazy ile ayrı parça olarak yüklenir.
 */
export default function BustGuideScene({ angle, onAngleChange, onReady }: BustGuideSceneProps) {
  const [animate] = useState(() => !window.matchMedia('(prefers-reduced-motion: reduce)').matches);
  const [start] = useState(() => {
    const azimuth = -MathUtils.degToRad(angle);
    const radius = CAMERA_DISTANCE * Math.sin(POLAR_ANGLE);
    return [
      radius * Math.sin(azimuth),
      CAMERA_DISTANCE * Math.cos(POLAR_ANGLE),
      radius * Math.cos(azimuth),
    ] as const;
  });

  return (
    <Canvas flat dpr={[1, 2]} shadows={false} frameloop={animate ? 'always' : 'demand'}>
      <ambientLight intensity={2.1} />
      {/* Işık kameraya bağlıdır; manken her açıdan aynı aydınlıkta görünür. */}
      <PerspectiveCamera makeDefault fov={31} position={[...start]}>
        <directionalLight position={[-3, 4, 1]} intensity={1.3} />
      </PerspectiveCamera>
      <Mannequin animate={animate} onReady={onReady} />
      <TurnControls angle={angle} onAngleChange={onAngleChange} />
    </Canvas>
  );
}
