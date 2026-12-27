import { OrbitControls, PerspectiveCamera, useGLTF } from '@react-three/drei';
import { Canvas, useFrame, useThree } from '@react-three/fiber';
import { useEffect, useLayoutEffect, useMemo, useRef, useState, type ComponentRef } from 'react';
import { MathUtils, Mesh, MeshStandardMaterial, type Group } from 'three';
import { MEASUREMENT_CODES, type MeasurementCode } from '../constants';

const MODEL_URL = '/models/mannequin.glb';
/** Kamera mankene hafif yukarıdan bakar; dikey açı sabittir. */
const POLAR_ANGLE = MathUtils.degToRad(80);
const BREATHS_PER_SECOND = 0.3;

type View = {
  /** Kameranın baktığı yükseklik ve mankene uzaklığı. */
  targetY: number;
  distance: number;
};

const TORSO_VIEW: View = { targetY: 0, distance: 7.6 };

/** Mezurası gövdenin dışına taşan ölçülerde kamera uzaklaşır. */
const VIEWS: Partial<Record<MeasurementCode, View>> = {
  'skirt-length': { targetY: -0.6, distance: 10.2 },
  'shirt-length': { targetY: -0.1, distance: 8.4 },
  'shoulder-to-ankle': { targetY: -1.8, distance: 15 },
};

/** Takılabilir kol yalnızca kol boyunda görünür; diğer ölçülerde mezurayı kapatır. */
const ARM_NODES = ['arm', 'arm-outline', 'arm-seams'];

function cameraPosition(angle: number, { targetY, distance }: View): [number, number, number] {
  const azimuth = -MathUtils.degToRad(angle);
  const radius = distance * Math.sin(POLAR_ANGLE);
  return [
    radius * Math.sin(azimuth),
    targetY + distance * Math.cos(POLAR_ANGLE),
    radius * Math.cos(azimuth),
  ];
}

export type MeasurementGuideSceneProps = {
  code: MeasurementCode;
  /** Mankenin dönüşü, derece (-180 – 180). */
  angle: number;
  onAngleChange: (angle: number) => void;
  onReady: () => void;
};

type MannequinProps = { code: MeasurementCode; animate: boolean; onReady: () => void };

function Mannequin({ code, animate, onReady }: MannequinProps) {
  // Dosya sıkıştırılmamıştır; Draco ve Meshopt çözücüleri indirilmez.
  const { scene: source } = useGLTF(MODEL_URL, false, false);
  // useGLTF her çağrıda aynı nesneyi verir; birden fazla sahne açılınca her biri kendi kopyasını kullanır.
  const scene = useMemo(() => source.clone(), [source]);
  const mannequin = useRef<Group>(null);

  const invalidate = useThree((state) => state.invalidate);

  useEffect(onReady, [onReady]);

  useLayoutEffect(() => {
    for (const option of MEASUREMENT_CODES) {
      for (const name of [`${option}-tape`, `${option}-tape-ticks`]) {
        const node = scene.getObjectByName(name);
        if (node) node.visible = option === code;
      }
    }
    for (const name of ARM_NODES) {
      const node = scene.getObjectByName(name);
      if (node) node.visible = code === 'arm-length';
    }
    invalidate();
  }, [code, invalidate, scene]);

  useFrame(({ clock }) => {
    if (!animate) return;
    const tape = mannequin.current?.getObjectByName(`${code}-tape`);
    if (!(tape instanceof Mesh)) return;
    if (!(tape.material instanceof MeshStandardMaterial)) return;
    const breath = (1 - Math.cos(clock.elapsedTime * BREATHS_PER_SECOND * 2 * Math.PI)) / 2;
    tape.material.emissive.copy(tape.material.color);
    tape.material.emissiveIntensity = breath * 0.6;
    for (const node of [tape, mannequin.current?.getObjectByName(`${code}-tape-ticks`)]) {
      node?.scale.set(1 + breath * 0.025, 1, 1 + breath * 0.025);
    }
  });

  return <primitive ref={mannequin} object={scene} />;
}

function TurnControls({ code, angle, onAngleChange }: Omit<MeasurementGuideSceneProps, 'onReady'>) {
  const controls = useRef<ComponentRef<typeof OrbitControls>>(null);
  const camera = useThree((state) => state.camera);
  const invalidate = useThree((state) => state.invalidate);
  const view = VIEWS[code] ?? TORSO_VIEW;
  const angleRef = useRef(angle);

  useLayoutEffect(() => {
    angleRef.current = angle;
  }, [angle]);

  // Ölçü değişince kamera o ölçünün uzaklığına ve açısına geçer.
  useLayoutEffect(() => {
    const current = controls.current;
    if (!current) return;
    camera.position.set(...cameraPosition(angleRef.current, view));
    current.target.set(0, view.targetY, 0);
    current.update();
    invalidate();
  }, [camera, invalidate, view]);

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
 * Ölçü rehberinin 3D sahnesi (g6-13, FR-6.5). three, fiber ve drei yalnızca bu dosyadan içe
 * aktarılır; dosya MeasurementGuide3D içinde React.lazy ile ayrı parça olarak yüklenir.
 */
export default function MeasurementGuideScene({
  code,
  angle,
  onAngleChange,
  onReady,
}: MeasurementGuideSceneProps) {
  const [animate] = useState(() => !window.matchMedia('(prefers-reduced-motion: reduce)').matches);
  const [start] = useState(() => cameraPosition(angle, VIEWS[code] ?? TORSO_VIEW));

  return (
    <Canvas flat dpr={[1, 2]} shadows={false} frameloop={animate ? 'always' : 'demand'}>
      <ambientLight intensity={2.1} />
      {/* Işık kameraya bağlıdır; manken her açıdan aynı aydınlıkta görünür. */}
      <PerspectiveCamera makeDefault fov={31} position={start}>
        <directionalLight position={[-3, 4, 1]} intensity={1.3} />
      </PerspectiveCamera>
      <Mannequin code={code} animate={animate} onReady={onReady} />
      <TurnControls code={code} angle={angle} onAngleChange={onAngleChange} />
    </Canvas>
  );
}
