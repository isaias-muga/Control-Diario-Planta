import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { Correccion } from '../models/correcciones';
import { Insumo, Unidad } from '../models/insumos';

@Injectable({ providedIn: 'root' })
export class InsumosService {
  private http = inject(HttpClient);
  private apiUrl = `${environment.apiUrl}/Insumos`;

  /** The whole catalog (active and inactive), sorted by name. */
  getAll(): Observable<Insumo[]> {
    return this.http.get<Insumo[]>(this.apiUrl);
  }

  create(nombre: string, unidad: Unidad): Observable<Insumo> {
    return this.http.post<Insumo>(this.apiUrl, { nombre, unidad });
  }

  /** Corrects the name, with a reason; the version is the one of the insumo that was read. */
  renombrar(id: string, nombre: string, motivo: string, version: string): Observable<Insumo> {
    return this.http.put<Insumo>(`${this.apiUrl}/${id}`, { nombre, motivo, version });
  }

  /** An insumo is never deleted: deactivating hides it from new purchases and keeps its stock and history. */
  desactivar(id: string, motivo: string): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/${id}/desactivar`, { motivo });
  }

  reactivar(id: string, motivo: string): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/${id}/reactivar`, { motivo });
  }

  getHistorial(id: string): Observable<Correccion[]> {
    return this.http.get<Correccion[]>(`${this.apiUrl}/${id}/historial`);
  }
}
