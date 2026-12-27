"""Rebuild the plugin-only 2.1.1 release for SPT 3.8.3-4.1.5 from source. It needs the older game clients.

The current release contains the published 2.1.1 files, so this is only for changing that plugin.
"""
from package_client_locale_prototype import main

if __name__ == "__main__":
    main(release_build=True)
