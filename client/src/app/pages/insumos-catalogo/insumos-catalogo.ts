import { Component, computed, inject, signal } from '@angular/core';
import { tap } from 'rxjs';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatDialog } from '@angular/material/dialog';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatMenuModule } from '@angular/material/menu';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { AuthService } from '../../services/auth';
import { InsumosService } from '../../services/insumos';
import { Insumo } from '../../models/insumos';
import { InsumoDialog } from '../../components/insumo-dialog/insumo-dialog';
import { MotivoDialog, MotivoDialogData } from '../../components/motivo-dialog/motivo-dialog';
import { HistorialDialog, HistorialDialogData } from '../../components/historial-dialog/historial-dialog';
import { etiquetaUnidad } from '../../utils/unidades';

/**
 * The catalog of insumos: name and unit. Everyone who reads sees it and the history of each insumo; only the Admin creates, renames,
 * deactivates and reactivates (the API refuses everybody else anyway). Inactive insumos are hidden unless asked for.
 */
@Component({
  selector: 'app-insumos-catalogo',
  imports: [
    MatCardModule,
    MatButtonModule,
    MatCheckboxModule,
    MatMenuModule,
    MatTableModule,
    MatTooltipModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './insumos-catalogo.html',
  styleUrl: './insumos-catalogo.css',
})
export class InsumosCatalogo {
  protected auth = inject(AuthService);
  private insumosService = inject(InsumosService);
  private snackBar = inject(MatSnackBar);
  private dialog = inject(MatDialog);

  protected readonly columnas = ['nombre', 'unidad', 'acciones'];
  protected readonly unidad = etiquetaUnidad;

  protected insumos = signal<Insumo[]>([]);
  protected loading = signal(true);
  protected error = signal<string | null>(null);
  protected mostrarInactivos = signal(false);
  protected visibles = computed(() => (this.mostrarInactivos() ? this.insumos() : this.insumos().filter((i) => i.activo)));
  protected hayInactivos = computed(() => this.insumos().some((i) => !i.activo));

  constructor() {
    this.cargar();
  }

  protected cargar(showSpinner = true): void {
    if (showSpinner) {
      this.loading.set(true);
    }
    this.error.set(null);
    this.insumosService.getAll().subscribe({
      next: (data) => {
        this.insumos.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('No se pudieron cargar los insumos.');
        this.loading.set(false);
      },
    });
  }

  protected nuevo(): void {
    this.dialog
      .open<InsumoDialog, void, Insumo>(InsumoDialog, { width: '480px', maxWidth: '95vw' })
      .afterClosed()
      .subscribe((creado) => {
        if (creado) {
          this.snackBar.open('Insumo creado.', 'Cerrar', { duration: 4000 });
          this.cargar(false);
        }
      });
  }

  /** Corrects the name, with a reason: the old name stays in the history. */
  protected corregirNombre(i: Insumo): void {
    this.abrirMotivo(
      {
        titulo: 'Corregir nombre',
        mensaje: 'El nombre anterior queda en el historial del insumo.',
        confirmar: 'Corregir',
        nombre: { etiqueta: 'Nombre', valor: i.nombre },
        // After a refusal (someone else changed it: 409) the list is reloaded, so the next try carries the current version
        guardar: (motivo, nombre) =>
          this.insumosService
            .renombrar(i.id, nombre ?? i.nombre, motivo, this.versionActual(i))
            .pipe(tap({ error: () => this.cargar(false) })),
      },
      'Nombre corregido.',
    );
  }

  /** An insumo is never deleted: it is deactivated (not offered for new purchases, stock and history kept) or reactivated. */
  protected cambiarEstado(i: Insumo): void {
    if (i.activo) {
      this.abrirMotivo(
        {
          titulo: 'Desactivar insumo',
          mensaje: `${i.nombre} deja de ofrecerse al registrar compras. Su stock y su historial se conservan, y se puede reactivar.`,
          confirmar: 'Desactivar',
          peligro: true,
          guardar: (motivo) => this.insumosService.desactivar(i.id, motivo),
        },
        'Insumo desactivado.',
      );
    } else {
      this.abrirMotivo(
        {
          titulo: 'Reactivar insumo',
          mensaje: `${i.nombre} vuelve a ofrecerse al registrar compras.`,
          confirmar: 'Reactivar',
          guardar: (motivo) => this.insumosService.reactivar(i.id, motivo),
        },
        'Insumo reactivado.',
      );
    }
  }

  protected verHistorial(i: Insumo): void {
    this.dialog.open<HistorialDialog, HistorialDialogData>(HistorialDialog, {
      data: {
        titulo: 'Historial del insumo',
        contexto: i.nombre,
        cargar: () => this.insumosService.getHistorial(i.id),
      },
      width: '520px',
      maxWidth: '95vw',
    });
  }

  private versionActual(i: Insumo): string {
    return this.insumos().find((x) => x.id === i.id)?.version ?? i.version ?? '';
  }

  private abrirMotivo(data: MotivoDialogData, mensaje: string): void {
    this.dialog
      .open<MotivoDialog, MotivoDialogData, boolean>(MotivoDialog, { data, width: '480px', maxWidth: '95vw' })
      .afterClosed()
      .subscribe((guardado) => {
        if (guardado) {
          this.snackBar.open(mensaje, 'Cerrar', { duration: 4000 });
          this.cargar(false);
        }
      });
  }
}
