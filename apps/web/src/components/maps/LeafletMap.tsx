
import { useEffect, useRef } from 'react';
import L from 'leaflet';
import { validCoordinates } from './coordinates';
import 'leaflet/dist/leaflet.css';
import './leaflet-map.css';

export interface MapLocation {
  id: string;
  name: string;
  latitude: number | null;
  longitude: number | null;
}

interface LeafletMapProps {
  locations: MapLocation[];
  label: string;
  className?: string;
  onPosition?: (latitude: number, longitude: number) => void;
}

export default function LeafletMap({
  locations,
  label,
  className = '',
  onPosition,
}: LeafletMapProps) {
  const container = useRef<HTMLDivElement>(null);
  const mapRef = useRef<L.Map | null>(null);
  const changed = useRef(onPosition);

  changed.current = onPosition;

  const editable = Boolean(onPosition);

  useEffect(() => {
    if (!container.current) return;

    const map = L.map(container.current, {
      center: [-16.29, -63.59],
      zoom: 5,
      scrollWheelZoom: false,
      zoomControl: true,
    });

    mapRef.current = map;

    L.tileLayer(
      'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
      {
        maxZoom: 19,
        attribution:
          '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
      },
    ).addTo(map);

    map.on('click', (event: L.LeafletMouseEvent) => {
      const { lat, lng } = event.latlng.wrap();

      if (validCoordinates(lat, lng)) {
        changed.current?.(
          Number(lat.toFixed(7)),
          Number(lng.toFixed(7)),
        );
      }
    });

    const observer =
      typeof ResizeObserver === 'undefined'
        ? null
        : new ResizeObserver(() => {
            map.invalidateSize();
          });

    observer?.observe(container.current);

    return () => {
      observer?.disconnect();
      map.remove();
      mapRef.current = null;
    };
  }, []);

  useEffect(() => {
    const map = mapRef.current;
    if (!map) return;

    const group = L.featureGroup().addTo(map);

    const valid = locations.filter((location) =>
      validCoordinates(
        location.latitude,
        location.longitude,
      ),
    );

    const icon = L.divIcon({
      className: 'clinic-marker-wrapper',
      html: '<span class="clinic-map-pin"></span>',
      iconSize: [28, 28],
      iconAnchor: [14, 14],
    });

    valid.forEach((location) => {
      const marker = L.marker(
        [location.latitude!, location.longitude!],
        {
          icon,
          title: location.name,
          draggable: editable,
        },
      ).addTo(group);

      const tooltip = document.createElement('span');
      tooltip.textContent = location.name;

      marker.bindTooltip(tooltip);

      if (editable) {
        marker.on('dragend', () => {
          const { lat, lng } = marker.getLatLng().wrap();

          if (validCoordinates(lat, lng)) {
            marker.setLatLng([lat, lng]);

            changed.current?.(
              Number(lat.toFixed(7)),
              Number(lng.toFixed(7)),
            );
          } else {
            marker.setLatLng([
              location.latitude!,
              location.longitude!,
            ]);
          }
        });
      }
    });

    if (valid.length === 1) {
      map.setView(
        [valid[0].latitude!, valid[0].longitude!],
        15,
      );
    } else if (valid.length > 1) {
      map.fitBounds(group.getBounds(), {
        padding: [32, 32],
        maxZoom: 16,
      });
    }

    return () => {
      group.remove();
    };
  }, [locations, editable]);

  return (
    <div
      className={`clinic-leaflet-map ${className}`}
      role="region"
      aria-label={label}
    >
      <div
        ref={container}
        className="clinic-leaflet-canvas"
      />
    </div>
  );
}
