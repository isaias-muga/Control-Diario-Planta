import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { InsumosService } from '../../services/insumos';
import { Insumo, Unidad } from '../../models/insumos';
import { INSUMO_NOMBRE_MAX_LENGTH } from '../../models/limits';
import { getApiErrorField, getApiErrorMessage } from '../../utils/api-error';
import { OPCIONES_UNIDAD } from '../../utils/unidades';

/** Creates an insumo of the catalog: its name and the unit it is counted in (fixed once created). Closes with the new insumo. */
@Component({
  selector: 'app-insumo-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule],
  templateUrl: './insumo-dialog.html',
  styleUrl: './insumo-dialog.css',
})
export class InsumoDialog {
  private insumos = inject(InsumosService);
  private fb = inject(FormBuilder).nonNullable;
  private dialogRef = inject<MatDialogRef<InsumoDialog, Insumo>>(MatDialogRef);

  protected readonly nombreMax = INSUMO_NOMBRE_MAX_LENGTH;
  protected readonly unidades = OPCIONES_UNIDAD;

  form = this.fb.group({
    nombre: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(INSUMO_NOMBRE_MAX_LENGTH)]],
    // No default: the unit cannot be changed later, so it is chosen on purpose
    unidad: ['' as Unidad | '', Validators.required],
  });
  protected saving = signal(false);
  protected saveError = signal<string | null>(null);
  protected nombreError = signal<string | null>(null);

  crear(): void {
    // A second click can arrive before the disabled button is rendered
    if (this.saving()) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.saveError.set(null);
    this.nombreError.set(null);
    const { nombre, unidad } = this.form.getRawValue();
    this.insumos.create(nombre.trim(), unidad as Unidad).subscribe({
      next: (creado) => {
        this.saving.set(false);
        this.dialogRef.close(creado);
      },
      error: (err: HttpErrorResponse) => {
        const mensaje = getApiErrorMessage(err, 'No se pudo crear el insumo.');
        if (getApiErrorField(err) === 'nombre') {
          this.nombreError.set(mensaje);
          this.form.controls.nombre.setErrors({ api: true });
        } else {
          this.saveError.set(mensaje);
        }
        this.saving.set(false);
      },
    });
  }
}
