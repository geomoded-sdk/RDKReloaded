#include "rdk/metadata.h"

namespace rdk {

bool InMemoryMetadataStore::get(const std::string& library_id, MetadataRecord* metadata) const {
    for (std::vector<MetadataRecord>::const_iterator it = records_.begin(); it != records_.end(); ++it) {
        if (it->library_id == library_id) {
            if (metadata) *metadata = *it;
            return true;
        }
    }
    return false;
}

bool InMemoryMetadataStore::put(const MetadataRecord& metadata, std::string* error) {
    if (metadata.library_id.empty()) {
        if (error) *error = "Metadata requires a library identifier.";
        return false;
    }
    for (std::vector<MetadataRecord>::iterator it = records_.begin(); it != records_.end(); ++it) {
        if (it->library_id == metadata.library_id) { *it = metadata; if (error) error->clear(); return true; }
    }
    records_.push_back(metadata);
    if (error) error->clear();
    return true;
}

MetadataRecord MetadataPipeline::associate(const LibraryEntry& entry, const IMetadataStore& store) const {
    MetadataRecord metadata;
    if (store.get(entry.stable_id, &metadata)) return metadata;
    metadata.library_id = entry.stable_id;
    metadata.display_title = entry.title;
    metadata.state = MetadataState::Missing;
    return metadata;
}

} // namespace rdk
