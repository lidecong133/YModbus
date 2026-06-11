# Repository Boundary

This repository is the Apache-2.0 open-source boundary for YModbus core libraries.

## Included

- Core Modbus protocol abstractions and frame models.
- TCP, RTU, and ASCII transport logic.
- Serial adapter package.
- Slave/server library components.
- Tests for core library behavior.
- Small console samples.
- Protocol and naming documentation.

## Excluded

- WinForms desktop workbench applications.
- Company branding assets.
- Payment or donation images.
- Installer and desktop packaging scripts.
- Manual QA evidence for desktop products.
- Private business documents, contracts, customer data, and archives.

## Maintenance Rule

Keep this repository independently buildable and releasable.

Desktop products may reference the core packages or source projects, but product-specific UI, branding, packaging, and support assets should stay outside this repository.
