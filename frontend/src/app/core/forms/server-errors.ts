import { FormGroup } from '@angular/forms';

/**
 * Muestra bajo cada campo el mensaje que devolvió la API (por ejemplo "Text" -> campo "text").
 * Devuelve true si logró ubicar al menos un campo.
 */
export function applyServerErrors(form: FormGroup, errors: Record<string, string[]>): boolean {
  let applied = false;

  for (const [property, messages] of Object.entries(errors)) {
    const name = property.charAt(0).toLowerCase() + property.slice(1);
    const control = form.get(name);

    if (control && messages.length > 0) {
      control.setErrors({ server: messages[0] });
      control.markAsTouched();
      applied = true;
    }
  }

  return applied;
}