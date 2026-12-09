import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { RuntimeConfig } from './runtime-config';

@Component({
  imports: [CommonModule],
  selector: 'app-product-overview',
  styleUrl: './product-overview.scss',
  templateUrl: './product-overview.html',
})
export class ProductOverview {
  readonly companyName = 'Nicera Software';
  readonly productName = 'Government Data Assistant';
  readonly config: RuntimeConfig = window.governmentDataAssistantConfig;
}
