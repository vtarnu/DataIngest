import { Component } from '@angular/core';
import { Dashboard } from './dashboard';
import { ProductOverview } from './product-overview';

@Component({
  imports: [Dashboard, ProductOverview],
  selector: 'app-root',
  template: '<app-dashboard /><app-product-overview />',
})
export class App {}
