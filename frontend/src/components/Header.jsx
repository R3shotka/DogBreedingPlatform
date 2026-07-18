function Header({ breederId, onBreederIdChange }) {
    return (
        <header className="app-header">
            <h1>Dog Breeding Platform</h1>
            <label>
                Breeder Id
                <input
                    type="text"
                    value={breederId}
                    onChange={(e) => onBreederIdChange(e.target.value)}
                    placeholder="e.g. 11111111-1111-1111-1111-111111111111"
                />
            </label>
        </header>
    )
}

export default Header